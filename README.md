# EF Core Named Query Filters: Lift Soft Delete, Keep the Tenant Filter

![cover](cover.png)

Sample for the dotnetacademy.dev lesson [EF Core Named Query Filters: Lift Soft Delete, Keep the Tenant Filter](https://dotnetacademy.dev/lesson/ef-core-named-query-filters-lift-soft-delete-keep-the-tenant-filter/644).

An `Invoice` entity has two global query filters: one hides soft-deleted rows, the other limits every query to the current tenant. Giving each filter a name lets an archive view turn off only the soft-delete rule while the tenant rule keeps working.

```csharp
modelBuilder.Entity<Invoice>()
    .HasQueryFilter(Filters.SoftDelete, i => !i.IsDeleted)
    .HasQueryFilter(Filters.Tenant, i => i.TenantId == TenantId);

// Archive view: deleted rows come back, other tenants stay hidden.
var archive = db.Invoices.IgnoreQueryFilters([Filters.SoftDelete]);
```

## Requirements

- .NET 11 SDK (`11.0.100`, see `global.json`)
- `Microsoft.EntityFrameworkCore.Sqlite` 11.0.0 (in-memory SQLite, no database server or Docker)

## Projects

| Project | What it shows |
|---|---|
| `TenantFilters` | Console app: two named filters on one entity, the default query, `IgnoreQueryFilters()` and `IgnoreQueryFilters([SoftDelete])`, plus the generated SQL |

## Run

```bash
dotnet run --project TenantFilters
```

Expected output:

```text
Default query                      -> ACME-001
IgnoreQueryFilters()               -> ACME-001, ACME-002 (deleted), GLOBEX-001, GLOBEX-002 (deleted)
IgnoreQueryFilters([SoftDelete])   -> ACME-001, ACME-002 (deleted)
```
