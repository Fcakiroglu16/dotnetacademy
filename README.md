# .NET 11 LINQ FullJoin for Reconciliation Reports

A reconciliation report needs to show invoices with or without payments and payments with or without invoices. `FullJoin` keeps records from both sides.

The key selectors identify matching rows. This overload returns a tuple, with `null` filling the missing side for reference types. A duplicate key produces one result for each matching pair, so group or aggregate first if the report needs one row per invoice.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --project src
```

Expected output

```text
- / 103
101 / -
102 / 102
```

The output includes one matched pair and one unmatched row from each source. The explicit sort makes the output deterministic for the check.

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-11/libraries#linq-join-improvements)
