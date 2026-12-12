# Run a manifest validator inside a batch worker

A batch worker delegates header validation to a companion command and uses the exit status to accept or reject a manifest. The same executable supplies the companion mode so the example has a reproducible child process.

The sample passes a realistic header as a single argument. It checks the success result from stdout and the rejection detail from stderr, along with each exit code.

Run from the branch root with the .NET 11 SDK.

```bash
dotnet run --project real-world
```

```text
Valid manifest: accepted
Invalid manifest: rejected (4), missing sku column
```
