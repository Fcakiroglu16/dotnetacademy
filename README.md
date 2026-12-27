# EF Core: Stop Check-Then-Write Races with a Filtered Unique Index

Lesson: [EF Core: Stop Check-Then-Write Races with a Filtered Unique Index](https://dotnetacademy.dev/lesson/ef-core-stop-check-then-write-races-with-a-filtered-unique-index/593)

Eight requests try to borrow the same tool at the same moment. With only an `AnyAsync` check, all eight get it. A filtered unique index lets the database accept one open loan per tool and reject the rest, while returned loans stay unlimited.

```csharp
model.Entity<Loan>()
    .HasIndex(l => l.ToolId)
    .IsUnique()
    .HasFilter("\"ReturnedOn\" IS NULL")
    .HasDatabaseName("IX_Loans_OneOpenLoanPerTool");
```

## Requirements

- .NET 11 SDK (`11.0.100` or later, see `global.json`)
- No database server or Docker: the sample uses a temporary SQLite file
- Package: `Microsoft.EntityFrameworkCore.Sqlite` 11.0.0

## Projects

| Project | What it shows |
| --- | --- |
| `ToolLoans` | Console app: the check-then-write race without the index, the same eight requests with a filtered unique index, and a second loan after the first one is returned |

## Run

```bash
dotnet run --project ToolLoans
```

Expected output:

```text
Check-then-write only:
  Lent: 8, AlreadyOut: 0
  Open loans for the ladder: 8
With the filtered unique index:
  Lent: 1, AlreadyOut: 7
  Open loans for the ladder: 1
  After return, next borrower: Lent
  Total loans in history: 2
```
