# .NET 11 Process Run and Capture for Child Programs

A tool often needs the standard output, standard error, and exit code of a child program. `RunAndCaptureTextAsync` returns all three in one call.

Pass each argument as a separate element. The sample invokes its own compiled assembly through the `dotnet` host, then checks both streams and a deliberate nonzero exit code. Inspect the status as part of your application logic.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --project src
```

Expected output

```text
stdout: report prepared
stderr: one row skipped
Exit code: 7
```

The child path is selected by the worker argument. It returns exit code 7 after writing to both streams. The parent verifies all three values independently.

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-11/libraries#run-and-capture-helpers)
