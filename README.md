# ASP.NET Core Server-Sent Events: Push Live State Without a Restart

![cover](cover.png)

Sample for the dotnetacademy.dev lesson [ASP.NET Core Server-Sent Events: Push Live State Without a Restart](https://dotnetacademy.dev/lesson/aspnet-core-server-sent-events-push-live-state-without-a-restart/645).

A minimal API streams entitlement snapshots with `TypedResults.ServerSentEvents`. A client in the same process reads the stream with `SseParser` and swaps its in-memory state each time the plan changes, with no restart and no polling.

```csharp
app.MapGet("/entitlements/stream", (EntitlementFeed feed, CancellationToken ct) =>
    TypedResults.ServerSentEvents(feed.WatchAsync(ct)));

var parser = SseParser.Create(stream, (eventType, data) =>
    JsonSerializer.Deserialize<Entitlement>(data, JsonSerializerOptions.Web)!);
await foreach (var item in parser.EnumerateAsync())
    current = item.Data;
```

## Requirements

- .NET 11 SDK (`11.0.100`, see `global.json`)
- No NuGet packages: `TypedResults.ServerSentEvents` is in ASP.NET Core and `SseParser` is in `System.Net.ServerSentEvents`, both part of the shared framework

## Projects

| Project | What it shows |
|---|---|
| `LiveEntitlements` | Minimal API with an SSE stream and a POST that publishes a new snapshot, plus a client that applies each event as it arrives |

## Run

```bash
dotnet run --project LiveEntitlements
```

Expected output:

```text
[service] event=entitlement id=1 plan=Basic maxSeats=5
[admin] upgrade to Pro
[service] event=entitlement id=2 plan=Pro maxSeats=50
[admin] cut seats to 20
[service] event=entitlement id=3 plan=Pro maxSeats=20
[service] now running with Pro, 20 seats
```
