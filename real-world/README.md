# Build prioritized dispatch queues in SQLite

A dispatch board needs one row per zone, with ready orders ordered by priority and then by reference. The database computes the compact list, so the dashboard can display each zone without loading individual rows for client-side grouping.

The in-memory SQLite fixture includes a canceled order and two ready orders with the same priority. The executable confirms that canceled work is excluded, ties are resolved by order reference, and ordering appears inside group_concat.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --project real-world
```

```text
East: SO-100, SO-111, SO-090
West: SO-210
```
