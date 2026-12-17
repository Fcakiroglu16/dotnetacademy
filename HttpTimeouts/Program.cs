using System.Diagnostics;
using System.Globalization;
using HttpTimeouts;
using Microsoft.Extensions.Http.Resilience;

// Same number format on every machine.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

await using var upstream = await SlowUpstream.StartAsync();
Console.WriteLine($"Upstream listening on {upstream.BaseAddress}");
Console.WriteLine();

// 1. What .NET gives you when you configure nothing.
Console.WriteLine("1. Defaults");
using (var plainClient = new HttpClient())
using (var plainHandler = new SocketsHttpHandler())
{
    Console.WriteLine($"   HttpClient.Timeout                 = {plainClient.Timeout}");
    Console.WriteLine($"   SocketsHttpHandler.ConnectTimeout  = {Describe(plainHandler.ConnectTimeout)}");
    Console.WriteLine($"   MaxConnectionsPerServer            = {plainHandler.MaxConnectionsPerServer}");
}
Console.WriteLine();

// 2. A connect that never completes, bounded by ConnectTimeout.
Console.WriteLine("2. ConnectTimeout");
using (var client = new HttpClient(Clients.BlackHoleHandler(TimeSpan.FromMilliseconds(500))))
{
    await Report("black-hole host, ConnectTimeout 0.5 s", async () =>
        await client.GetStringAsync(new Uri(upstream.BaseAddress, "/fast")));
}
Console.WriteLine();

// 3. The overall timeout covers sending the request and reading the headers.
Console.WriteLine("3. HttpClient.Timeout");
using (var client = new HttpClient(Clients.TunedHandler(TimeSpan.FromSeconds(2)))
{
    BaseAddress = upstream.BaseAddress,
    Timeout = TimeSpan.FromSeconds(1)
})
{
    await Report("5 s response, Timeout 1 s", async () =>
        await client.GetStringAsync("/slow?ms=5000"));

    // 4. With ResponseHeadersRead the body is yours: the client timeout no longer applies.
    Console.WriteLine();
    Console.WriteLine("4. Streaming a slow body with ResponseHeadersRead");
    await Report("2 s body, Timeout 1 s, no token", async () =>
    {
        using var response = await client.GetAsync(
            "/trickle?bytes=20&delayMs=100", HttpCompletionOption.ResponseHeadersRead);
        var body = await response.Content.ReadAsStringAsync();
        return $"read {body.Length} bytes";
    });

    await Report("2 s body, own 1 s token", async () =>
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        using var response = await client.GetAsync(
            "/trickle?bytes=20&delayMs=100", HttpCompletionOption.ResponseHeadersRead, cts.Token);
        var body = await response.Content.ReadAsStringAsync(cts.Token);
        return $"read {body.Length} bytes";
    });
}
Console.WriteLine();

// 5. Who owns the overall deadline once the standard resilience pipeline is added?
Console.WriteLine("5. Resilience pipeline vs HttpClient.Timeout (pipeline total 3 s)");
using (var resilient = Clients.Resilient(upstream.BaseAddress, TimeSpan.FromSeconds(1.5), ShortPipeline))
{
    Console.WriteLine($"   Timeout 1.5 s set before the handler     -> HttpClient.Timeout is now {Describe(resilient.Http.Timeout)}");
    await Report("  request", async () => await resilient.Http.GetStringAsync("/slow?ms=5000"));
}

using (var resilient = Clients.Resilient(upstream.BaseAddress, TimeSpan.FromSeconds(1.5), ShortPipeline, reapplyTimeout: true))
{
    Console.WriteLine($"   Timeout 1.5 s set after the handler      -> HttpClient.Timeout is now {Describe(resilient.Http.Timeout)}");
    await Report("  request", async () => await resilient.Http.GetStringAsync("/slow?ms=5000"));
}
Console.WriteLine();

// 6. Retries multiply attempts, including for POST unless you turn that off.
Console.WriteLine("6. Retries");
using (var resilient = Clients.Resilient(upstream.BaseAddress, Timeout.InfiniteTimeSpan, ShortPipeline))
{
    await resilient.Http.GetAsync("/flaky?key=get");
    await resilient.Http.PostAsync("/flaky?key=post", content: null);
}
using (var safe = Clients.Resilient(upstream.BaseAddress, Timeout.InfiniteTimeSpan, options =>
{
    ShortPipeline(options);
    options.Retry.DisableForUnsafeHttpMethods();
}))
{
    await safe.Http.PostAsync("/flaky?key=post-safe", content: null);
}
Console.WriteLine($"   GET  to a failing upstream               -> {upstream.AttemptsFor("get")} attempts");
Console.WriteLine($"   POST to a failing upstream               -> {upstream.AttemptsFor("post")} attempts");
Console.WriteLine($"   POST with DisableForUnsafeHttpMethods    -> {upstream.AttemptsFor("post-safe")} attempt");
Console.WriteLine();

// 7. The arithmetic nobody does: three retries on top of the 100 s default.
var worstCase = RetryBudget.WorstCase(TimeSpan.FromSeconds(100), retries: 3, baseDelay: TimeSpan.FromSeconds(2));
Console.WriteLine("7. Worst case without a total cap");
Console.WriteLine($"   4 x 100 s attempts + 2 + 4 + 8 s backoff = {worstCase.TotalSeconds} s ({worstCase.TotalMinutes:0.0} min)");

// Small, fast numbers so the demo finishes in seconds. The shape is the same in production.
static void ShortPipeline(HttpStandardResilienceOptions options)
{
    options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(1);
    options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(3);
    options.Retry.Delay = TimeSpan.FromMilliseconds(100);
    options.Retry.UseJitter = false;
}

static string Describe(TimeSpan value) =>
    value == Timeout.InfiniteTimeSpan ? "Infinite" : value.ToString("c");

static async Task Report(string label, Func<Task<string>> action)
{
    var stopwatch = Stopwatch.StartNew();
    string outcome;
    try
    {
        outcome = await action();
    }
    catch (Exception ex)
    {
        outcome = ex.InnerException is null
            ? ex.GetType().Name
            : $"{ex.GetType().Name} ({ex.InnerException.GetType().Name})";
    }

    Console.WriteLine($"   {label,-40} -> {outcome} after {stopwatch.Elapsed.TotalSeconds:0.0} s");
}
