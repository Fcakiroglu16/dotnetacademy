# EF Core SaveChanges vs Explicit Transactions: When One Save Is Enough

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[EF Core SaveChanges vs Explicit Transactions: When One Save Is Enough](https://dotnetacademy.dev/lesson/ef-core-savechanges-vs-explicit-transactions-when-one-save-is-enough/496).

```csharp
// One SaveChangesAsync: EF Core applies every tracked change in one transaction.
db.Orders.Add(order);
await db.SaveChangesAsync();

// ExecuteUpdateAsync runs at once, outside SaveChangesAsync,
// so join both writes with the smallest explicit transaction.
await using var transaction = await db.Database.BeginTransactionAsync();
foreach (var line in lines)
{
    await TakeStockAsync(db, line);
}

db.Orders.Add(order);
await db.SaveChangesAsync(); // joins the open transaction and does not commit
await transaction.CommitAsync();
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- `Microsoft.EntityFrameworkCore.Sqlite` 11.0.1
- No server or Docker: every scenario uses its own temporary SQLite file

## Projects

| Project | What it shows |
| --- | --- |
| `StockOrders` | Seven scenarios on a small shop with a `CHECK` constraint on stock: one atomic save, the same writes split over two saves, a lost update between two contexts, a set-based `ExecuteUpdateAsync` decrement, and an explicit transaction that joins it with `SaveChangesAsync` |
| `StockOrders.Tests` | Nine xUnit tests that assert the committed database state after each scenario |

## Run

```bash
dotnet run --project StockOrders
dotnet test
```
