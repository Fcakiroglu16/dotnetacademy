# EF Core Audit Interceptors Miss ExecuteUpdate: Stamp Bulk Updates Too

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[EF Core Audit Interceptors Miss ExecuteUpdate: Stamp Bulk Updates Too](https://dotnetacademy.dev/lesson/ef-core-audit-interceptors-miss-executeupdate-stamp-bulk-updates-too/505).

```csharp
// SaveChangesInterceptor: stamps rows that go through SaveChanges.
entry.Entity.UpdatedAt = now;
entry.Entity.UpdatedBy = user.Name;
// ...
// ExecuteUpdate skips SaveChanges, so the bulk update stamps the columns itself.
await db.Invoices
    .Where(i => i.Number == "INV-001")
    .ExecuteUpdateAsync(s => s
        .SetProperty(i => i.Status, InvoiceStatus.Void)
        .SetAuditFields(clock, user));
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- `Microsoft.EntityFrameworkCore.Sqlite` 11.0.1 (restored from NuGet). The database is in-memory SQLite: no server, no Docker

## Projects

| Project | What it shows |
| --- | --- |
| `AuditInterceptor` | A `SaveChangesInterceptor` that fills `CreatedAt/By` and `UpdatedAt/By`, three users writing the same invoice, an `ExecuteUpdateAsync` that leaves the audit columns stale, and a `SetAuditFields` extension that stamps bulk updates |

## Run

```bash
dotnet run --project AuditInterceptor
```
