using System.Diagnostics;
using HttpTimeouts;
using Microsoft.Extensions.Http.Resilience;
using Polly.Timeout;

namespace HttpTimeouts.Tests;

// One upstream for the whole class; tests use distinct keys so counts never mix.
public sealed class UpstreamFixture : IAsyncLifetime
{
    public SlowUpstream Upstream { get; private set; } = null!;

    public async Task InitializeAsync() => Upstream = await SlowUpstream.StartAsync();

    public async Task DisposeAsync() => await Upstream.DisposeAsync();
}

public sealed class TimeoutTests(UpstreamFixture fixture) : IClassFixture<UpstreamFixture>
{
    private Uri BaseAddress => fixture.Upstream.BaseAddress;

    private static void ShortPipeline(HttpStandardResilienceOptions options)
    {
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(1);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(3);
        options.Retry.Delay = TimeSpan.FromMilliseconds(100);
        options.Retry.UseJitter = false;
    }

    [Fact]
    public void Defaults_are_100_seconds_overall_and_an_infinite_connect()
    {
        using var client = new HttpClient();
        using var handler = new SocketsHttpHandler();

        Assert.Equal(TimeSpan.FromSeconds(100), client.Timeout);
        Assert.Equal(Timeout.InfiniteTimeSpan, handler.ConnectTimeout);
        Assert.Equal(int.MaxValue, handler.MaxConnectionsPerServer);
    }

    [Fact]
    public async Task ConnectTimeout_fails_fast_when_the_handshake_never_completes()
    {
        using var client = new HttpClient(Clients.BlackHoleHandler(TimeSpan.FromMilliseconds(500)));
        var stopwatch = Stopwatch.StartNew();

        var ex = await Assert.ThrowsAsync<TaskCanceledException>(
            () => client.GetStringAsync(new Uri(BaseAddress, "/fast")));

        Assert.IsType<TimeoutException>(ex.InnerException);
        Assert.InRange(stopwatch.Elapsed, TimeSpan.FromMilliseconds(400), TimeSpan.FromSeconds(3));
    }

    [Fact]
    public async Task HttpClient_Timeout_cancels_a_response_that_never_arrives()
    {
        using var client = new HttpClient { BaseAddress = BaseAddress, Timeout = TimeSpan.FromSeconds(1) };
        var stopwatch = Stopwatch.StartNew();

        var ex = await Assert.ThrowsAsync<TaskCanceledException>(
            () => client.GetStringAsync("/slow?ms=5000"));

        Assert.IsType<TimeoutException>(ex.InnerException);
        Assert.InRange(stopwatch.Elapsed, TimeSpan.FromMilliseconds(900), TimeSpan.FromSeconds(4));
    }

    [Fact]
    public async Task HttpClient_Timeout_does_not_cover_a_streamed_body()
    {
        using var client = new HttpClient { BaseAddress = BaseAddress, Timeout = TimeSpan.FromSeconds(1) };
        var stopwatch = Stopwatch.StartNew();

        using var response = await client.GetAsync(
            "/trickle?bytes=20&delayMs=100", HttpCompletionOption.ResponseHeadersRead);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(20, body.Length);
        Assert.True(stopwatch.Elapsed > client.Timeout, $"Body took {stopwatch.Elapsed}, longer than the client timeout.");
    }

    [Fact]
    public async Task Your_own_token_bounds_a_streamed_body()
    {
        using var client = new HttpClient { BaseAddress = BaseAddress, Timeout = Timeout.InfiniteTimeSpan };
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            using var response = await client.GetAsync(
                "/trickle?bytes=20&delayMs=100", HttpCompletionOption.ResponseHeadersRead, cts.Token);
            await response.Content.ReadAsStringAsync(cts.Token);
        });
    }

    [Fact]
    public async Task Standard_handler_makes_TotalRequestTimeout_the_ceiling()
    {
        using var resilient = Clients.Resilient(BaseAddress, TimeSpan.FromSeconds(1.5), ShortPipeline);
        var stopwatch = Stopwatch.StartNew();

        await Assert.ThrowsAsync<TimeoutRejectedException>(
            () => resilient.Http.GetStringAsync("/slow?ms=5000"));

        Assert.Equal(Timeout.InfiniteTimeSpan, resilient.Http.Timeout);
        Assert.InRange(stopwatch.Elapsed, TimeSpan.FromSeconds(2.8), TimeSpan.FromSeconds(6));
    }

    [Fact]
    public async Task A_timeout_set_after_the_handler_cuts_the_pipeline_short()
    {
        using var resilient = Clients.Resilient(
            BaseAddress, TimeSpan.FromSeconds(1.5), ShortPipeline, reapplyTimeout: true);
        var stopwatch = Stopwatch.StartNew();

        var ex = await Assert.ThrowsAsync<TaskCanceledException>(
            () => resilient.Http.GetStringAsync("/slow?ms=5000"));

        Assert.IsType<TimeoutException>(ex.InnerException);
        Assert.InRange(stopwatch.Elapsed, TimeSpan.FromSeconds(1.4), TimeSpan.FromSeconds(2.8));
    }

    [Fact]
    public async Task Standard_handler_retries_GET_and_POST_three_times()
    {
        using var resilient = Clients.Resilient(BaseAddress, Timeout.InfiniteTimeSpan, ShortPipeline);

        using var get = await resilient.Http.GetAsync("/flaky?key=test-get");
        using var post = await resilient.Http.PostAsync("/flaky?key=test-post", content: null);

        Assert.Equal(System.Net.HttpStatusCode.ServiceUnavailable, get.StatusCode);
        Assert.Equal(4, fixture.Upstream.AttemptsFor("test-get"));
        Assert.Equal(4, fixture.Upstream.AttemptsFor("test-post"));
    }

    [Fact]
    public async Task DisableForUnsafeHttpMethods_sends_POST_only_once()
    {
        using var resilient = Clients.Resilient(BaseAddress, Timeout.InfiniteTimeSpan, options =>
        {
            ShortPipeline(options);
            options.Retry.DisableForUnsafeHttpMethods();
        });

        using var post = await resilient.Http.PostAsync("/flaky?key=test-post-safe", content: null);
        using var get = await resilient.Http.GetAsync("/flaky?key=test-get-safe");

        Assert.Equal(1, fixture.Upstream.AttemptsFor("test-post-safe"));
        Assert.Equal(4, fixture.Upstream.AttemptsFor("test-get-safe"));
    }

    [Fact]
    public void Three_retries_on_the_100_second_default_add_up_to_414_seconds()
    {
        var worstCase = RetryBudget.WorstCase(
            TimeSpan.FromSeconds(100), retries: 3, baseDelay: TimeSpan.FromSeconds(2));

        Assert.Equal(TimeSpan.FromSeconds(414), worstCase);
    }
}
