# Disposing a ref struct in C#: Pattern-Based using and IDisposable

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[Disposing a ref struct in C#: Pattern-Based using and IDisposable](https://dotnetacademy.dev/lesson/disposing-a-ref-struct-in-c-pattern-based-using-and-idisposable/603).

```csharp
public ref struct PooledBuffer          // no IDisposable
{
    // ...
    public void Dispose() { /* return the array to the pool */ }
}

using (var buffer = new PooledBuffer(100)) { /* ... */ }   // found by pattern

static void Process<T>(T resource) where T : IDisposable, allows ref struct
{
    using (resource) { /* ... */ }    // C# 13+: ref struct implementing IDisposable
}
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- No NuGet packages

## Projects

| Project | What it shows |
| --- | --- |
| `RefStructDisposal` | A pooled-buffer `ref struct` disposed by `using` through its public `Dispose()` alone, `using var` returning the array before an exception leaves the method, and a `ref struct` that implements `IDisposable` used through a generic method with the `allows ref struct` anti-constraint |

## Run

```bash
dotnet run --project RefStructDisposal
```
