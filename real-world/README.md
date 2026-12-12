# Read warehouse stock using a two-part key

A fulfillment worker checks whether a warehouse has enough stock to pick an item. The inventory adapter exposes a read-only table keyed by warehouse and SKU. Its extension indexer lets a caller supply those values directly.

The sample distinguishes an empty bin from one without an inventory record. It verifies a pickable SKU in Istanbul, a known bin with no stock in Ankara, and an untracked bin that requires investigation.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --project real-world
```

```text
IST / CH-01: pick 2
ANK / CH-01: replenish
ANK / CH-02: stock untracked
```
