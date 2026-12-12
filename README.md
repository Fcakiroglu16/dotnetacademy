# C# 15 Labeled Break and Continue in Nested Loops

A batch has several rows. A rejected entry should skip its entire row, and a stop marker should end the entire scan. Both operations originate in the inner loop.

`continue scan` starts the next iteration of the outer `foreach`. `break scan` exits that loop altogether. Place the label directly on the loop, and use a label that describes the operation.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --project src
```

Expected output

```text
ready
```

The first row is discarded before its second item is visited. The second row adds ready, then its stop marker prevents the scan from reaching the last row.

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15#labeled-break-and-continue)
