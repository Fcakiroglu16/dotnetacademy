# EF Core Retries Without Double Charges: Verify the Commit First

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[EF Core Retries Without Double Charges: Verify the Commit First](https://dotnetacademy.dev/lesson/ef-core-retries-without-double-charges-verify-the-commit-first/647).

```csharp
var strategy = db.Database.CreateExecutionStrategy();
await strategy.ExecuteInTransactionAsync(
    db,
    operation: (context, ct) => context.SaveChangesAsync(acceptAllChangesOnSuccess: false, ct),
    verifySucceeded: async (context, ct) =>
    {
        var landed = await context.Charges.AsNoTracking()
            .AnyAsync(c => c.RequestId == requestId, ct);
        Console.WriteLine($"   verifySucceeded: row is there = {landed}");
        return landed;
    });
db.ChangeTracker.AcceptAllChanges();
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- `Microsoft.EntityFrameworkCore.Sqlite` 11.0.1
- No server or Docker: the sample writes a temporary SQLite file

## Projects

| Project | What it shows |
| --- | --- |
| `PaymentRetries` | A retrying execution strategy plus an interceptor that fails right after `COMMIT`: plain `SaveChangesAsync` stores one payment twice, a unique request id turns that into an error, and `ExecuteInTransactionAsync` with `verifySucceeded` stores it exactly once |

## Run

```bash
dotnet run --project PaymentRetries
```
