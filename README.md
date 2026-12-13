# Idempotent POST Endpoints in ASP.NET Core with Idempotency Keys

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[Idempotent POST Endpoints in ASP.NET Core with Idempotency Keys](https://dotnetacademy.dev/lesson/idempotent-post-endpoints-in-aspnet-core-with-idempotency-keys/486).

```csharp
// The database decides which request owns a key.
entity.HasIndex(r => new { r.UserId, r.Key }).IsUnique();

app.MapPost("/orders", CreateOrderAsync)
   .AddEndpointFilter<IdempotencyFilter<CreateOrder>>();
// same key + same body   -> stored response replayed (Idempotent-Replayed: true)
// same key + other body  -> 422
// same key, still running -> 409
// handler throws          -> key released, retry runs again
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- Nothing else: EF Core with a SQLite file in the temp folder

## Projects

| Project | What it shows |
| --- | --- |
| `Idempotency.Api` | Minimal API with an `IdempotencyFilter<TRequest>` endpoint filter: Idempotency-Key header, request hash, unique (user, key) index, stored and replayed responses, 409/422, key release on failure |
| `Idempotency.Tests` | Seven xUnit tests: missing key, replay, different body, per-user keys, concurrent requests, failure and retry, replayed validation errors |

## Run

```bash
dotnet run --project Idempotency.Api
dotnet test
```
