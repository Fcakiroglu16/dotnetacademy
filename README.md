# EF Core 11 Ordered String Aggregation in SQLite

A tag report needs a deterministic order inside each comma-separated list. EF Core 11 can translate ordering inside a string aggregation to SQLite.

The `OrderBy` inside `string.Join` sorts elements within each group. The outer `OrderBy` sorts the report rows. SQLite 3.44 or later supports this SQL syntax. The sample verifies the generated SQL and executes the query against an in-memory database.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --project src
```

Expected output

```text
1: alpha, zeta
2: beta
```

The generated SQL places ORDER BY inside group_concat. The SQLite query returns alpha before zeta even though the sample inserts zeta first.

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-11.0/whatsnew#ordering-in-string-aggregation)
