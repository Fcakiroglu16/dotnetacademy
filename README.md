# EF Core 11: Fix N+1 Queries, Cartesian Explosion and In-Memory Filtering

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[EF Core 11: Fix N+1 Queries, Cartesian Explosion and In-Memory Filtering](https://dotnetacademy.dev/lesson/ef-core-11-fix-n1-queries-cartesian-explosion-and-in-memory-filtering/490).

```csharp
db.Orders
    .Where(o => o.Id == id)
    .AsSplitQuery()
    .Select(o => new OrderDetailDto(o.Id, o.OrderNumber, o.Status, o.OrderDate, o.Total,
        o.Items.OrderBy(i => i.Id).Select(i => new OrderItemDto(i.Id, i.ProductName, i.Quantity, i.UnitPrice)).ToList(),
        o.Notes.OrderBy(n => n.Id).Select(n => new OrderNoteDto(n.Id, n.Body, n.CreatedAt)).ToList()))
    .FirstOrDefaultAsync();
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- `Microsoft.EntityFrameworkCore.Sqlite` 11.0.1
- No Docker or database server: the shop runs in an in-memory SQLite database

## Projects

| Project | What it shows |
| --- | --- |
| `ShopQueries` | A seeded shop (5,000 orders), three slow queries and their fixes, and a command interceptor that counts SQL commands and rows read |
| `ShopQueries.Tests` | Six xUnit tests: rows and commands of each slow and fast query, `WHERE`/`ORDER BY` in the SQL, and identical results before and after each fix |

## Run

```bash
dotnet run --project ShopQueries
dotnet test
```
