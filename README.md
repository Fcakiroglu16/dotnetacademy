# ASP.NET Core Request Timeouts: The Middleware Signals, Your Code Stops

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[ASP.NET Core Request Timeouts: The Middleware Signals, Your Code Stops](https://dotnetacademy.dev/lesson/aspnet-core-request-timeouts-the-middleware-signals-your-code-stops/602).

```csharp
builder.Services.AddRequestTimeouts(options =>
    options.AddPolicy("fast", new RequestTimeoutPolicy
    {
        Timeout = TimeSpan.FromMilliseconds(300),
        TimeoutStatusCode = StatusCodes.Status504GatewayTimeout
    }));
// ...
app.UseRequestTimeouts();
// ...
app.MapGet("/flow", async (Warehouse warehouse, CancellationToken token) =>
        Results.Ok(await warehouse.ReadAsync("flow", token)))
    .WithRequestTimeout("fast");
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- Nothing else: the app hosts the minimal API and calls it with `HttpClient` in the same process
- Run it without a debugger attached: the request timeouts middleware does not fire under a debugger

## Projects

| Project | What it shows |
| --- | --- |
| `RequestTimeouts` | Four endpoints behind a 300 ms request timeout policy calling an 800 ms dependency: one ignores the token and returns 200, one flows it and gets a 504, one has already started its response and is cut off, one gives the dependency its own 150 ms budget with a linked token |

## Run

```bash
dotnet run --project RequestTimeouts
```
