# Verify Webhook Signatures in ASP.NET Core: HMAC, Replay Window and Deduplication

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[Verify Webhook Signatures in ASP.NET Core: HMAC, Replay Window and Deduplication](https://dotnetacademy.dev/lesson/verify-webhook-signatures-in-aspnet-core-hmac-replay-window-and-deduplication/502).

```csharp
app.MapPost("/webhooks/payments", (WebhookMessage message, Fulfilment fulfilment) =>
    {
        fulfilment.Ship(message.ReadJson<OrderPaid>()!);
        return Results.Ok();
    })
    .AddEndpointFilter<VerifyWebhookFilter>();
// forged or tampered body -> 401, handler never runs
// timestamp outside 5 min -> 401
// same webhook-id again   -> 200 + Webhook-Duplicate: true, handler not run again
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- Nothing else: no packages, no provider account. The demo signs its own deliveries with a random secret

## Projects

| Project | What it shows |
| --- | --- |
| `WebhookSignatures` | Standard Webhooks style signing (HMAC-SHA256 over `id.timestamp.body`), a `WebhookMessage` that keeps the raw body bytes, and an endpoint filter that checks the timestamp window, compares signatures in constant time, supports several signatures for secret rotation and skips redeliveries |

## Run

```bash
dotnet run --project WebhookSignatures
```
