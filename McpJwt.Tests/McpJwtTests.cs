using McpJwt.Server;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;

namespace McpJwt.Tests;

public sealed class McpJwtTests : IAsyncLifetime
{
    private readonly DemoTokenIssuer _issuer = new();
    private WebApplication _app = null!;
    private Uri _endpoint = null!;

    public async Task InitializeAsync()
    {
        _app = McpServerApp.Build(_issuer, clockSkew: TimeSpan.Zero);
        await _app.StartAsync();
        _endpoint = _app.McpEndpoint();
    }

    public async Task DisposeAsync() => await _app.DisposeAsync();

    [Fact]
    public async Task Request_without_token_gets_401_with_a_bearer_challenge()
    {
        var (status, challenge) = await McpDemoClient.RawInitializeAsync(_endpoint, token: null);

        Assert.Equal(401, status);
        Assert.StartsWith("Bearer", challenge);
    }

    [Fact]
    public async Task User_without_role_does_not_see_the_management_tool()
    {
        var token = _issuer.CreateToken("bob", [], TimeSpan.FromMinutes(10));
        await using var client = await McpDemoClient.ConnectWithFixedTokenAsync(_endpoint, token);

        Assert.Equal(["list_projects"], await client.ToolNamesAsync());
    }

    [Fact]
    public async Task User_without_role_cannot_call_the_management_tool_by_name()
    {
        var token = _issuer.CreateToken("bob", [], TimeSpan.FromMinutes(10));
        await using var client = await McpDemoClient.ConnectWithFixedTokenAsync(_endpoint, token);

        var failure = await Assert.ThrowsAsync<McpProtocolException>(() =>
            client.CallTextAsync("cloud_costs", new() { ["month"] = "2026-11" }));

        Assert.Contains("Access forbidden", failure.Message);
        Assert.DoesNotContain(_app.Services.GetRequiredService<AuditLog>().Entries, e => e.StartsWith("cloud_costs"));
    }

    [Fact]
    public async Task Management_role_from_the_token_unlocks_the_tool_and_the_audit_log_names_the_person()
    {
        var token = _issuer.CreateToken("alice", ["Management"], TimeSpan.FromMinutes(10));
        await using var client = await McpDemoClient.ConnectWithFixedTokenAsync(_endpoint, token);

        Assert.Equal(["cloud_costs", "list_projects"], await client.ToolNamesAsync());
        Assert.Equal("Cloud costs for 2026-11: 64,730 EUR", await client.CallTextAsync("cloud_costs", new() { ["month"] = "2026-11" }));
        Assert.Contains("cloud_costs called by alice", _app.Services.GetRequiredService<AuditLog>().Entries);
    }

    [Fact]
    public async Task Expired_wrong_audience_and_tampered_tokens_are_rejected()
    {
        var valid = _issuer.CreateToken("alice", ["Management"], TimeSpan.FromMinutes(10));
        var expired = _issuer.CreateToken("alice", ["Management"], TimeSpan.FromMinutes(1), notBefore: DateTime.UtcNow.AddMinutes(-2));
        var otherAudience = _issuer.CreateToken("alice", ["Management"], TimeSpan.FromMinutes(10), audience: "https://other.example");
        var foreignIssuer = new DemoTokenIssuer().CreateToken("alice", ["Management"], TimeSpan.FromMinutes(10));

        Assert.Equal(200, (await McpDemoClient.RawInitializeAsync(_endpoint, valid)).Status);
        Assert.Equal(401, (await McpDemoClient.RawInitializeAsync(_endpoint, expired)).Status);
        Assert.Equal(401, (await McpDemoClient.RawInitializeAsync(_endpoint, otherAudience)).Status);
        Assert.Equal(401, (await McpDemoClient.RawInitializeAsync(_endpoint, DemoTokenIssuer.Tamper(valid))).Status);
        Assert.Equal(401, (await McpDemoClient.RawInitializeAsync(_endpoint, foreignIssuer)).Status);
    }

    [Fact]
    public async Task Default_clock_skew_still_accepts_a_token_that_expired_a_minute_ago()
    {
        var expired = _issuer.CreateToken("alice", ["Management"], TimeSpan.FromMinutes(1), notBefore: DateTime.UtcNow.AddMinutes(-2));
        await using var lenient = McpServerApp.Build(_issuer);
        await lenient.StartAsync();

        Assert.Equal(200, (await McpDemoClient.RawInitializeAsync(lenient.McpEndpoint(), expired)).Status);
        Assert.Equal(401, (await McpDemoClient.RawInitializeAsync(_endpoint, expired)).Status);
    }

    [Fact]
    public async Task Token_provider_renews_the_token_so_calls_keep_working_after_expiry()
    {
        var fixedToken = _issuer.CreateToken("alice", ["Management"], TimeSpan.FromSeconds(3));
        var provider = new CachingTokenProvider(
            () => _issuer.CreateToken("alice", ["Management"], TimeSpan.FromSeconds(3)),
            renewBefore: TimeSpan.FromSeconds(1));
        await using var fixedClient = await McpDemoClient.ConnectWithFixedTokenAsync(_endpoint, fixedToken);
        await using var renewingClient = await McpDemoClient.ConnectWithTokenProviderAsync(_endpoint, provider);
        Assert.Equal(1, provider.TokensIssued);

        await Task.Delay(TimeSpan.FromSeconds(4));

        var failure = await Record.ExceptionAsync(() => fixedClient.CallTextAsync("list_projects"));
        Assert.Contains("401", failure?.Message);
        Assert.Equal("Apollo, Borealis, Cygnus", await renewingClient.CallTextAsync("list_projects"));
        Assert.Equal(2, provider.TokensIssued);
    }
}
