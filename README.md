# Hot Chocolate 16 Opt-In Features: Ship GraphQL Fields Before They Are Stable

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[Hot Chocolate 16 Opt-In Features: Ship GraphQL Fields Before They Are Stable](https://dotnetacademy.dev/lesson/hot-chocolate-16-opt-in-features-ship-graphql-fields-before-they-are-stable/504).

```csharp
public sealed class Book
{
    // ...
    [RequiresOptIn("aiSummaries")]
    public string? AiSummary { get; init; }
}

var executor = await new ServiceCollection()
    .AddGraphQL()
    .AddQueryType<Query>()
    .ModifyOptions(o => o.EnableOptInFeatures = true)
    .OptInFeatureStability("aiSummaries", "experimental")
    .BuildRequestExecutorAsync();
// { __type(name: "Book") { fields(includeOptIn: ["aiSummaries"]) { name requiresOptIn } } }
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- `HotChocolate` 16.8.3 (restored from NuGet). No web server: queries run in process

## Projects

| Project | What it shows |
| --- | --- |
| `OptInFeatures` | A book catalog with an opt-in field and an opt-in enum value, stability labels per feature, and six queries that compare default introspection, `includeOptIn`, `__schema.optInFeatures` and a normal query on the hidden field |

## Run

```bash
dotnet run --project OptInFeatures
```
