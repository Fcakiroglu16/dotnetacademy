using System.Net.ServerSentEvents;
using System.Text.Json;
using LiveEntitlements;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Logging.ClearProviders();
builder.Services.AddSingleton<EntitlementFeed>();

var app = builder.Build();

// One long-lived response per client; each snapshot is one SSE event.
app.MapGet("/entitlements/stream", (EntitlementFeed feed, CancellationToken ct) =>
    TypedResults.ServerSentEvents(feed.WatchAsync(ct)));

// The licensing back office changes the plan here.
app.MapPost("/entitlements", (PlanChange change, EntitlementFeed feed) =>
    TypedResults.Ok(feed.Publish(change.Plan, change.MaxSeats)));

await app.StartAsync();
using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

// --- The running service: it keeps the latest entitlement in memory. ---
var current = default(Entitlement);
var firstSnapshot = new TaskCompletionSource();
var done = new TaskCompletionSource();

var listener = Task.Run(async () =>
{
    await using var stream = await http.GetStreamAsync("/entitlements/stream");
    var parser = SseParser.Create(stream, (eventType, data) =>
        JsonSerializer.Deserialize<Entitlement>(data, JsonSerializerOptions.Web)!);

    await foreach (var item in parser.EnumerateAsync())
    {
        current = item.Data; // swap the state in place, no restart
        Console.WriteLine($"[service] event={item.EventType} id={item.EventId} " +
                          $"plan={current.Plan} maxSeats={current.MaxSeats}");
        firstSnapshot.TrySetResult();
        if (current.Version == 3) done.TrySetResult();
    }
});

await firstSnapshot.Task;
Console.WriteLine("[admin] upgrade to Pro");
await http.PostAsJsonAsync("/entitlements", new PlanChange("Pro", 50));
Console.WriteLine("[admin] cut seats to 20");
await http.PostAsJsonAsync("/entitlements", new PlanChange("Pro", 20));

await done.Task.WaitAsync(TimeSpan.FromSeconds(10));
Console.WriteLine($"[service] now running with {current!.Plan}, {current.MaxSeats} seats");

await app.StopAsync();

record PlanChange(string Plan, int MaxSeats);
