# C# Overload Resolution: A New string Overload Can Hijack JsonNode Calls

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[C# Overload Resolution: A New string Overload Can Hijack JsonNode Calls](https://dotnetacademy.dev/lesson/c-overload-resolution-a-new-string-overload-can-hijack-jsonnode-calls/506).

```csharp
public static string Evaluate(JsonNode? node) => EvaluatorV1.Describe(node);

// Added later. Evaluate("42") and Evaluate(null) now bind here, with no error.
public static string Evaluate(string json) => "parsed text, " + EvaluatorV1.Describe(JsonNode.Parse(json));
// ...
// The fix: JSON text gets its own method name.
public static string EvaluateJson(string json) => "parsed text, " + EvaluatorV1.Describe(JsonNode.Parse(json));
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- No NuGet packages: `System.Text.Json` ships with .NET

## Projects

| Project | What it shows |
| --- | --- |
| `StringOverloadTrap` | Four versions of one API: a `JsonNode?` method, the same method with a `string` overload added, an attempted fix with `OverloadResolutionPriority`, and the fix with a separate method name. Each call prints which method ran and what it received |

## Run

```bash
dotnet run --project StringOverloadTrap
```

The build prints one `CS8625` warning on purpose: it is the only signal the compiler gives for the `Evaluate(null)` call that moved to the new overload.
