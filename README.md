# Ban Risky APIs at Build Time with BannedApiAnalyzers

![cover](cover.png)

Lesson: [Ban Risky APIs at Build Time with BannedApiAnalyzers in .NET](https://dotnetacademy.dev/lesson/ban-risky-apis-at-build-time-with-bannedapianalyzers-in-net/499)

A banned API list turns a code-review comment into a build error. `BannedSymbols.txt` names each API and the replacement, and `Microsoft.CodeAnalysis.BannedApiAnalyzers` reports every use as `RS0030`:

```text
P:System.DateTime.Now;Use TimeProvider.GetUtcNow() so the time is UTC and can be faked in tests.
M:System.Net.Http.HttpClient.#ctor;Inject a typed client from IHttpClientFactory instead.
P:System.Threading.Tasks.Task`1.Result;Await the task instead of blocking a thread on it.
```

## Requirements

- .NET 11 SDK (11.0.100 or later)

## Projects

| Path | What it is |
| --- | --- |
| `Directory.Build.props` | Adds the analyzer, the banned list and `AnalysisLevel` to every project; makes `RS0030` an error |
| `BannedSymbols.txt` | The banned APIs and the message shown for each |
| `BannedApis/AiDraft.cs` | A typical AI-written draft; compiled only with `-p:IncludeDraft=true` |
| `BannedApis/GreetingService.cs` | The same feature written with `TimeProvider` and a typed `HttpClient` |
| `BannedApis/Program.cs` | Runs the service with a fake clock and an offline stub handler |

## Run

```bash
dotnet build                          # clean build, 0 warnings
dotnet run --project BannedApis       # prints the greetings at 09:00 and 15:00 UTC
dotnet build -p:IncludeDraft=true     # fails with three RS0030 errors from AiDraft.cs
```
