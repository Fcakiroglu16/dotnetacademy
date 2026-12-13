using System.Text.Json;
using Idempotency.Api;

var databasePath = Path.Combine(Path.GetTempPath(), $"orders-{Guid.NewGuid():N}.db");
await using var app = OrdersApp.Build(databasePath, inventoryDelay: TimeSpan.FromMilliseconds(300));
await app.StartAsync();
var client = new OrdersClient(new HttpClient { BaseAddress = app.BaseAddress() });

var book = new CreateOrder("book", 1);

Print("1) No Idempotency-Key", await client.PostAsync(book, key: null));

var first = await client.PostAsync(book, key: "key-1");
Print("2) First POST with key-1", first);

var retry = await client.PostAsync(book, key: "key-1");
Print("3) Retry with key-1 (same body)", retry);
Console.WriteLine($"   same order id: {OrderId(first) == OrderId(retry)}");

Print("4) key-1 with a different body", await client.PostAsync(new CreateOrder("book", 5), key: "key-1"));

Print("5) key-1 sent by another user", await client.PostAsync(book, key: "key-1", user: "bob"));

Console.WriteLine("6) Two concurrent POSTs with key-2");
var concurrent = await Task.WhenAll(
    client.PostAsync(new CreateOrder("lamp", 1), "key-2"),
    client.PostAsync(new CreateOrder("lamp", 1), "key-2"));
foreach (var attempt in concurrent.OrderBy(a => a.Status))
{
    Print("   attempt", attempt);
}

Print("   retry after both finished", await client.PostAsync(new CreateOrder("lamp", 1), "key-2"));

var flaky = new CreateOrder("flaky-widget", 1);
Print("7) Handler fails (inventory down)", await client.PostAsync(flaky, "key-3"));
Print("   retry with key-3", await client.PostAsync(flaky, "key-3"));

Console.WriteLine($"Orders stored: {await client.CountAsync()}");

await app.StopAsync();
File.Delete(databasePath);

static void Print(string label, OrderAttempt attempt)
{
    var detail = attempt.Status is >= 200 and < 300
        ? $"order …{OrderId(attempt)[^8..]}"
        : JsonDocument.Parse(attempt.Body).RootElement.GetProperty("title").GetString();
    Console.WriteLine($"{label}: {attempt.Status} {detail}{(attempt.Replayed ? " (replayed)" : "")}");
}

static string OrderId(OrderAttempt attempt) =>
    JsonDocument.Parse(attempt.Body).RootElement.GetProperty("id").GetString()!;
