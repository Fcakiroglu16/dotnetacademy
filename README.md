# Captive Dependencies in .NET DI: When a Singleton Holds a Scoped Service

![cover](cover.png)

Lesson: [Captive Dependencies in .NET DI: When a Singleton Holds a Scoped Service](https://dotnetacademy.dev/lesson/captive-dependencies-in-net-di-when-a-singleton-holds-a-scoped-service/605)

A singleton that takes a scoped service in its constructor keeps that one instance for the life of the app. Every request then shares it. This sample shows the leak, makes the container reject it at startup with `ValidateScopes` and `ValidateOnBuild`, and fixes it with `IServiceScopeFactory`.

```csharp
// The bug: a singleton captures a scoped service.
public sealed class AuditLogger(RequestContext context) { /* ... */ }

// The fix: open a scope when scoped work is needed.
public sealed class CleanupJob(IServiceScopeFactory scopeFactory)
{
    public string RunOnce()
    {
        using IServiceScope scope = scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<RequestContext>();
        // ...
    }
}
```

## Requirements

- .NET 11 SDK (`11.0.100` or later, see `global.json`)
- `Microsoft.Extensions.DependencyInjection` 11.0.1

## Projects

| Project | What it shows |
| --- | --- |
| `CaptiveDependency` | Console app: a singleton that captures a scoped `RequestContext` and shares it across requests, the startup error from `ValidateScopes` + `ValidateOnBuild`, and the `IServiceScopeFactory` fix |

## Run

```bash
dotnet run --project CaptiveDependency
```
