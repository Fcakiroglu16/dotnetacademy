using System.Collections.Concurrent;

namespace HttpTimeouts;

// A local dependency that misbehaves in the three classic ways:
// it answers late, it streams its body slowly, or it keeps failing.
public sealed class SlowUpstream : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly ConcurrentDictionary<string, int> _attempts = new();

    private SlowUpstream(WebApplication app) => _app = app;

    public Uri BaseAddress { get; private set; } = null!;

    // How many requests /flaky received for one ?key= value.
    public int AttemptsFor(string key) => _attempts.GetValueOrDefault(key);

    public static async Task<SlowUpstream> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        var app = builder.Build();
        var upstream = new SlowUpstream(app);

        app.MapGet("/fast", () => "ok");

        // Answers only after ?ms= milliseconds.
        app.MapGet("/slow", async (int ms, CancellationToken ct) =>
        {
            await Task.Delay(ms, ct);
            return "late";
        });

        // Sends the headers at once, then one byte every ?delayMs= milliseconds.
        app.MapGet("/trickle", async (HttpContext ctx, int bytes, int delayMs) =>
        {
            ctx.Response.ContentType = "text/plain";
            await ctx.Response.StartAsync(ctx.RequestAborted);
            for (var i = 0; i < bytes; i++)
            {
                await Task.Delay(delayMs, ctx.RequestAborted);
                await ctx.Response.Body.WriteAsync("x"u8.ToArray(), ctx.RequestAborted);
                await ctx.Response.Body.FlushAsync(ctx.RequestAborted);
            }
        });

        // Always 503 Service Unavailable, and counts every attempt per ?key=.
        app.MapMethods("/flaky", ["GET", "POST"], (string key) =>
        {
            upstream._attempts.AddOrUpdate(key, 1, (_, count) => count + 1);
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        });

        await app.StartAsync();

        // Port 0 asks the OS for a free port; app.Urls now holds the real address.
        upstream.BaseAddress = new Uri(app.Urls.First());
        return upstream;
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();
}
