# Combine two carrier quotes in an async shipping service

Checkout asks two carriers for a quote and selects the cheaper option. The service starts both requests before awaiting them and forwards the caller's cancellation token. An in-memory HTTP handler supplies repeatable responses without contacting a carrier.

The executable checks the selected quote and inspects the compiled async method. This shows that the business result survives the Runtime Async build option. It does not measure throughput or latency.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --project real-world
```

```text
Selected carrier: economy at 5.75
Runtime Async compiled quote selector
```
