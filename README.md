# .NET 11 In-Process Crash Reports: Read Your App's Last Words as JSON

![cover](cover.png)

Lesson: [.NET 11 In-Process Crash Reports: Read Your App's Last Words as JSON](https://dotnetacademy.dev/lesson/net-11-in-process-crash-reports-read-your-apps-last-words-as-json/646)

When a .NET 11 process crashes on Linux or macOS, the runtime can write a short crash report from inside the dying process: the signal, every thread, the crashing thread's managed stack and the loaded modules. No dump file and no `createdump`. One environment variable prints it to stderr; a second one also saves it as JSON.

This sample crashes a child copy of itself in six ways, with the report turned on, and reads each JSON report back.

```csharp
// The two settings that turn the in-process crash report on.
start.Environment["DOTNET_EnableCrashReport"] = "1";
start.Environment["DOTNET_CrashReportRootPath"] = reportDir;
```

## Requirements

- .NET 11 SDK (`11.0.100` or later, see `global.json`)
- Linux or macOS (the crash report is not written on Windows)
- No NuGet packages

## Projects

| Project | What it shows |
| --- | --- |
| `CrashReports` | Console app: starts itself as a child with the crash report settings, crashes it (unhandled exception, `FailFast`, stack overflow, access violation, `Environment.Exit`, SIGKILL) and prints the exit code and what each `*.crashreport.json` says |

## Run

```bash
dotnet run --project CrashReports
```

Tested on macOS (arm64) and in the `mcr.microsoft.com/dotnet/sdk:11.0` Linux container. `DOTNET_CrashReportRootPath` is not documented yet, so its name or behaviour may change in a servicing release.
