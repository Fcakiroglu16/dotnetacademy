# Build a warehouse pick-list tool from separate source files

A warehouse operator runs a small command to list the pickable lines of one order. The entry file handles the order argument, a separate file owns the selection rule, and a third file supplies deterministic sample orders.

The command filters canceled lines and sorts the remaining items by storage bin. The same entry file can run a verification mode with assertions for the expected pick list and for a missing order.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --file real-world/Program.cs -- ORD-42
```

```text
Bin A-03: 2 × CH-01
Bin B-01: 1 × CH-02
```

```bash
dotnet run --file real-world/Program.cs -- --verify
```

```text
Pick-list checks passed.
```
