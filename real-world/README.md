# Export warehouse events for downstream replay

An inventory worker emits a stock adjustment and a transfer as JSON Lines. The replay step uses record IDs to ignore a duplicate event, as can happen when a producer retries a batch.

The executable confirms that each write becomes one complete line, including the duplicate, and that replay processes each event ID once. The in-memory ID set is a demonstration of the replay contract. A service resuming across runs would persist its processed IDs and the associated writes together.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --project real-world
```

```text
Written JSONL records: 3
Replay: A-101 adjustment, A-102 transfer
```
