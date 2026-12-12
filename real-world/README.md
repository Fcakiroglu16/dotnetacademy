# Import complete purchase orders from a feed

A purchasing job validates the lines of each order before committing it. A line with an invalid amount discards that order. An end-of-feed marker stops the import, leaving any partial order uncommitted.

The example stages line amounts locally and records the order only after the inner loop finishes. The test checks that a rejected order contributes no total and that processing stops before the next order.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --project real-world
```

```text
PO-102 committed for 45.00
Rejected orders: 1
```
