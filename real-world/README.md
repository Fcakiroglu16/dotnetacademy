# Merge routing labels from a webhook

An order-routing worker receives labels from the account configuration and from a shipment webhook. It merges both sources with a mandatory audit label. A case-insensitive set prevents differently cased spellings of the same route from generating duplicate work.

The executable verifies that Fulfillment and FULFILLMENT collapse into one route, that optional labels survive the merge, and that callers can look up the audit label with another casing.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --project real-world
```

```text
Routing labels: audit, fulfillment, priority, returns
```
