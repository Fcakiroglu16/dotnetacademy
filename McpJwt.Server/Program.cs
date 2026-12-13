using McpJwt.Server;

var issuer = new DemoTokenIssuer();

// The main server uses ClockSkew = 0 so that expiry is visible immediately.
await using var app = McpServerApp.Build(issuer, clockSkew: TimeSpan.Zero);
await app.StartAsync();
var endpoint = app.McpEndpoint();

Console.WriteLine("1) No token");
var (status, challenge) = await McpDemoClient.RawInitializeAsync(endpoint, token: null);
Console.WriteLine($"   {status} WWW-Authenticate: {challenge}");

Console.WriteLine("2) bob, no role");
var bobToken = issuer.CreateToken("bob", roles: [], TimeSpan.FromMinutes(10));
await using (var bob = await McpDemoClient.ConnectWithFixedTokenAsync(endpoint, bobToken))
{
    Console.WriteLine($"   tools/list: {string.Join(", ", await bob.ToolNamesAsync())}");
    Console.WriteLine($"   list_projects: {await bob.CallTextAsync("list_projects")}");
    try
    {
        await bob.CallTextAsync("cloud_costs", new() { ["month"] = "2026-11" });
    }
    catch (Exception ex)
    {
        Console.WriteLine($"   cloud_costs: {ex.GetType().Name}: {ex.Message}");
    }
}

Console.WriteLine("3) alice, role Management");
var aliceToken = issuer.CreateToken("alice", roles: ["Management"], TimeSpan.FromMinutes(10));
await using (var alice = await McpDemoClient.ConnectWithFixedTokenAsync(endpoint, aliceToken))
{
    Console.WriteLine($"   tools/list: {string.Join(", ", await alice.ToolNamesAsync())}");
    Console.WriteLine($"   cloud_costs: {await alice.CallTextAsync("cloud_costs", new() { ["month"] = "2026-11" })}");
}

Console.WriteLine("4) Tokens the server rejects");
var expired = issuer.CreateToken("alice", ["Management"], TimeSpan.FromMinutes(1), notBefore: DateTime.UtcNow.AddMinutes(-2));
var otherAudience = issuer.CreateToken("alice", ["Management"], TimeSpan.FromMinutes(10), audience: "https://other.example");
var tampered = DemoTokenIssuer.Tamper(aliceToken);
foreach (var (name, token) in new[] { ("expired", expired), ("other audience", otherAudience), ("tampered signature", tampered) })
{
    (status, challenge) = await McpDemoClient.RawInitializeAsync(endpoint, token);
    Console.WriteLine($"   {name}: {status}");
}

Console.WriteLine("5) The same expired token against a server with the default ClockSkew (5 minutes)");
await using (var lenient = McpServerApp.Build(issuer))
{
    await lenient.StartAsync();
    (status, _) = await McpDemoClient.RawInitializeAsync(lenient.McpEndpoint(), expired);
    Console.WriteLine($"   expired one minute ago: {status}");
    await lenient.StopAsync();
}

Console.WriteLine("6) A 3-second token held in a fixed header vs. a token provider");
var shortToken = issuer.CreateToken("alice", ["Management"], TimeSpan.FromSeconds(3));
var provider = new CachingTokenProvider(
    () => issuer.CreateToken("alice", ["Management"], TimeSpan.FromSeconds(3)),
    renewBefore: TimeSpan.FromSeconds(1));
await using (var fixedClient = await McpDemoClient.ConnectWithFixedTokenAsync(endpoint, shortToken))
await using (var renewingClient = await McpDemoClient.ConnectWithTokenProviderAsync(endpoint, provider))
{
    Console.WriteLine($"   fixed header, first call:    {await fixedClient.CallTextAsync("list_projects")}");
    Console.WriteLine($"   token provider, first call:  {await renewingClient.CallTextAsync("list_projects")}");
    await Task.Delay(TimeSpan.FromSeconds(4));
    try
    {
        await fixedClient.CallTextAsync("list_projects");
        Console.WriteLine("   fixed header, after expiry:  accepted");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"   fixed header, after expiry:  {ex.GetType().Name}: {ex.Message}");
    }

    Console.WriteLine($"   token provider, after expiry: {await renewingClient.CallTextAsync("list_projects")}");
    Console.WriteLine($"   tokens issued by the provider: {provider.TokensIssued}");
}

Console.WriteLine("Audit log:");
foreach (var entry in app.Services.GetRequiredService<AuditLog>().Entries)
{
    Console.WriteLine($"   {entry}");
}

await app.StopAsync();
