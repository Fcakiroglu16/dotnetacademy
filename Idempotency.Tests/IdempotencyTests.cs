using System.Text.Json;
using Idempotency.Api;
using Microsoft.AspNetCore.Builder;

namespace Idempotency.Tests;

public sealed class IdempotencyTests : IAsyncLifetime
{
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"orders-test-{Guid.NewGuid():N}.db");
    private WebApplication _app = null!;
    private OrdersClient _client = null!;

    public async Task InitializeAsync()
    {
        // A short inventory delay keeps the first request "in progress" long enough for the concurrency test.
        _app = OrdersApp.Build(_databasePath, inventoryDelay: TimeSpan.FromMilliseconds(300));
        await _app.StartAsync();
        _client = new OrdersClient(new HttpClient { BaseAddress = _app.BaseAddress() });
    }

    public async Task DisposeAsync()
    {
        await _app.DisposeAsync();
        File.Delete(_databasePath);
    }

    private static string OrderId(OrderAttempt attempt) =>
        JsonDocument.Parse(attempt.Body).RootElement.GetProperty("id").GetString()!;

    [Fact]
    public async Task Post_without_a_key_is_rejected_and_creates_nothing()
    {
        var attempt = await _client.PostAsync(new CreateOrder("book", 1), key: null);

        Assert.Equal(400, attempt.Status);
        Assert.Equal(0, await _client.CountAsync());
    }

    [Fact]
    public async Task Retry_with_the_same_key_replays_the_first_response_and_creates_one_order()
    {
        var first = await _client.PostAsync(new CreateOrder("book", 1), "key-1");
        var retry = await _client.PostAsync(new CreateOrder("book", 1), "key-1");

        Assert.Equal(201, first.Status);
        Assert.False(first.Replayed);
        Assert.Equal(201, retry.Status);
        Assert.True(retry.Replayed);
        Assert.Equal(OrderId(first), OrderId(retry));
        Assert.Equal(1, await _client.CountAsync());
    }

    [Fact]
    public async Task Same_key_with_a_different_body_is_rejected_with_422()
    {
        await _client.PostAsync(new CreateOrder("book", 1), "key-1");

        var attempt = await _client.PostAsync(new CreateOrder("book", 5), "key-1");

        Assert.Equal(422, attempt.Status);
        Assert.Equal(1, await _client.CountAsync());
    }

    [Fact]
    public async Task Keys_are_scoped_per_user()
    {
        var alice = await _client.PostAsync(new CreateOrder("book", 1), "key-1", user: "alice");
        var bob = await _client.PostAsync(new CreateOrder("book", 1), "key-1", user: "bob");

        Assert.Equal(201, bob.Status);
        Assert.False(bob.Replayed);
        Assert.NotEqual(OrderId(alice), OrderId(bob));
        Assert.Equal(2, await _client.CountAsync());
    }

    [Fact]
    public async Task Concurrent_requests_with_the_same_key_run_the_handler_once()
    {
        var attempts = await Task.WhenAll(
            _client.PostAsync(new CreateOrder("lamp", 1), "key-2"),
            _client.PostAsync(new CreateOrder("lamp", 1), "key-2"));

        Assert.Equal([201, 409], attempts.Select(a => a.Status).Order());
        Assert.Equal(1, await _client.CountAsync());

        var later = await _client.PostAsync(new CreateOrder("lamp", 1), "key-2");
        Assert.True(later.Replayed);
        Assert.Equal(OrderId(attempts.Single(a => a.Status == 201)), OrderId(later));
    }

    [Fact]
    public async Task A_failed_request_releases_its_key_so_the_retry_runs_again()
    {
        var failed = await _client.PostAsync(new CreateOrder("flaky-widget", 1), "key-3");
        var retry = await _client.PostAsync(new CreateOrder("flaky-widget", 1), "key-3");

        Assert.Equal(500, failed.Status);
        Assert.Equal(201, retry.Status);
        Assert.False(retry.Replayed);
        Assert.Equal(1, await _client.CountAsync());
    }

    [Fact]
    public async Task Validation_errors_are_stored_and_replayed_too()
    {
        var first = await _client.PostAsync(new CreateOrder("book", 0), "key-4");
        var retry = await _client.PostAsync(new CreateOrder("book", 0), "key-4");

        Assert.Equal(400, first.Status);
        Assert.Equal(400, retry.Status);
        Assert.True(retry.Replayed);
        Assert.Equal(0, await _client.CountAsync());
    }
}
