# .NET 11 dotnet run Environment Variables with -e

A developer may need a different mode for one invocation of a console app. `dotnet run -e KEY=VALUE` supplies a variable to the launched process from the command line.

The application reads the variable through the ordinary environment API. Pass `-e` before the `--` argument separator if you also supply application arguments. The sample checks that the launched process received the expected value.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --project src -e REPORT_MODE=summary
```

Expected output

```text
Report mode: summary
```

The REPORT_MODE variable is passed to the process started by this invocation. The executable checks for summary and exits with an error if the command supplies a different value.

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-11/sdk#pass-environment-variables-with-dotnet-run)
