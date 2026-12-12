# Extract incident IDs from a mixed-platform log export

An on-call tool merges logs from different hosts and extracts incident IDs only from ERROR records. One export can contain CRLF, LF and a Unicode paragraph separator, so the pattern must recognize all three without carrying separator characters into the result.

The executable checks the extracted IDs and messages in order. The INFO line contains an incident-like ID, which verifies that the parser does not mistake it for an error.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --project real-world
```

```text
INC-104: inventory timeout
INC-209: carrier unavailable
INC-310: invoice stalled
```
