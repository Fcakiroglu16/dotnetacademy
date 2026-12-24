# When the Client Hangs Up: Cancellation in ASP.NET Core

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[When the Client Hangs Up: Cancellation in ASP.NET Core](https://dotnetacademy.dev/lesson/cancellation-in-aspnet-core-stop-work-when-the-client-hangs-up/507).

```csharp
// A CancellationToken parameter is bound to HttpContext.RequestAborted.
app.MapGet("/reports/flow-token", async (CancellationToken ct) =>
{
    await Task.Delay(200, ct);           // stops when the client disconnects
    // ...
});

await CommitAsync(id, CancellationToken.None); // once started, it must finish
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- Nothing else: the app hosts the minimal API and calls it with `HttpClient` in the same process

## Projects

| Project | What it shows |
| --- | --- |
| `RequestAbortedDemo` | Three minimal API endpoints called by a client that hangs up after 300 ms: one ignores the token and keeps working, one flows `RequestAborted` and stops, one abandons validation but finishes its commit with `CancellationToken.None` |

## Run

```bash
dotnet run --project RequestAbortedDemo
```
