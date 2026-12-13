# C# 15 Union Types in Marten 10: LINQ Queries and Events

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[C# 15 Union Types in Marten 10: LINQ Queries and Events](https://dotnetacademy.dev/lesson/c-15-union-types-in-marten-10-linq-queries-and-events/484).

```csharp
[JsonUnion(TypeClassifier = typeof(JsonUnionTypeStructuralClassifier))]
public union Payment(Card, Cash);

session.Query<Invoice>().Where(x => x.Payment.Value is Card);
session.Query<Invoice>().Where(x => ((Card)x.Payment.Value!).Last4 == last4);

public union AccountEvent(AccountCredited, AccountDebited);
public void Apply(AccountEvent e) { /* one Apply for every case */ }
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- Docker: the console app and the tests start a throwaway `postgres:17-alpine` container (Testcontainers)

## Projects

| Project | What it shows |
| --- | --- |
| `MartenUnions` | A union as a document member, LINQ through `.Value`, the stored JSON, union events aggregated by one `Apply`, and the shapes Marten refuses |
| `MartenUnions.Tests` | Seven xUnit tests against PostgreSQL: type tests, case members (`!=` included), default union, ordering, JSON shape, events, refusals |

## Run

```bash
dotnet run --project MartenUnions
dotnet test
```
