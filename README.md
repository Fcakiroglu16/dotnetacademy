# HttpClient Timeouts in .NET: Connect, Body and Resilience Deadlines

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[HttpClient Timeouts in .NET: Connect, Body and Resilience Deadlines](https://dotnetacademy.dev/lesson/httpclient-timeouts-in-net-connect-body-and-resilience-deadlines/495).

```csharp
var handler = new SocketsHttpHandler
{
    ConnectTimeout = connectTimeout,
    PooledConnectionLifetime = TimeSpan.FromMinutes(2)
};

using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
using var response = await client.GetAsync(
    "/trickle?bytes=20&delayMs=100", HttpCompletionOption.ResponseHeadersRead, cts.Token);
var body = await response.Content.ReadAsStringAsync(cts.Token);

builder.AddStandardResilienceHandler(configure);
options.Retry.DisableForUnsafeHttpMethods();
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- `Microsoft.Extensions.Http.Resilience` 11.1.0
- No network access, database or Docker: the slow upstream is a Kestrel app started in-process on `127.0.0.1`

## Projects

| Project | What it shows |
| --- | --- |
| `HttpTimeouts` | The default timeouts, a `ConnectTimeout` against a host that never answers, `HttpClient.Timeout` on a late response, a streamed body that outlives the client timeout, who owns the deadline once `AddStandardResilienceHandler` is added, retries for GET and POST, and the worst-case retry arithmetic |
| `HttpTimeouts.Tests` | Ten xUnit tests that assert each of those behaviours against the in-process upstream |

## Run

```bash
dotnet run --project HttpTimeouts
dotnet test
```
