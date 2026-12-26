# EF Core Optimistic Concurrency: Stop Lost Updates with Tokens and ExecuteUpdate

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[EF Core Optimistic Concurrency: Stop Lost Updates with Tokens and ExecuteUpdate](https://dotnetacademy.dev/lesson/ef-core-optimistic-concurrency-stop-lost-updates-with-tokens-and-executeupdate/511).

```csharp
// A concurrency token: EF Core adds it to the UPDATE's WHERE clause.
modelBuilder.Entity<Lot>()
    .Property(l => l.Version)
    .IsConcurrencyToken();

// Compare-and-swap in one statement: the rule lives in WHERE.
await db.Lots
    .Where(l => l.Id == 1 && l.CurrentPrice < amount)
    .ExecuteUpdateAsync(setters => setters
        .SetProperty(l => l.CurrentPrice, amount)
        .SetProperty(l => l.LeadingBidder, bidder)
        .SetProperty(l => l.Version, Guid.NewGuid()));
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- `Microsoft.EntityFrameworkCore.Sqlite` 11.0.1
- No server or Docker: each scenario uses its own temporary SQLite file

## Projects

| Project | What it shows |
| --- | --- |
| `AuctionBids` | One auction lot and three races: a lost bid without a token, a `DbUpdateConcurrencyException` with a `Version` concurrency token and a fresh re-read, and 20 parallel bids through an `ExecuteUpdateAsync` compare-and-swap. It prints the `UPDATE` SQL of each approach |

## Run

```bash
dotnet run --project AuctionBids
```
