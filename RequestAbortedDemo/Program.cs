using RequestAbortedDemo;

var builder = WebApplication.CreateSlimBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:5089");
builder.Logging.ClearProviders();

var app = builder.Build();
app.MapReportEndpoints();
await app.StartAsync();

using var client = new HttpClient { BaseAddress = new Uri("http://127.0.0.1:5089") };

await CallAndHangUp(HttpMethod.Get, "/reports/ignore-token");
await CallAndHangUp(HttpMethod.Get, "/reports/flow-token");
await CallAndHangUp(HttpMethod.Post, "/orders/42/confirm");

await app.StopAsync();

// The client gives up after 300 ms. HttpClient then closes the connection,
// which is what Kestrel sees as "the client hung up".
async Task CallAndHangUp(HttpMethod method, string path)
{
    Console.WriteLine();
    Log.Write("client", $"{method} {path} (hanging up after 300 ms)");

    using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
    try
    {
        await client.SendAsync(new HttpRequestMessage(method, path), timeout.Token);
    }
    catch (TaskCanceledException)
    {
        Log.Write("client", "gave up and closed the connection");
    }

    await Task.Delay(1200); // give the server time to show what it does next
}
