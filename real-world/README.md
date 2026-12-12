# Select a fulfillment report for one invocation

A job operator runs a warehouse report in summary or detail mode and chooses a warehouse through command-local environment variables. The executable takes the report date as an application argument after the separator.

The example filters by warehouse and date. The branch README provides two invocations with different environments, so the same executable demonstrates a summary total and a line-by-line report.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --project real-world -e REPORT_MODE=summary -e REPORT_WAREHOUSE=IST -- 2026-12-12
```

```text
2026-12-12 IST: 2 orders, 5 units
```

```bash
dotnet run --project real-world -e REPORT_MODE=detail -e REPORT_WAREHOUSE=ANK -- 2026-12-12
```

```text
ORD-29: 7 units
```
