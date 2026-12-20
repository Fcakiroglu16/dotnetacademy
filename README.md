# ASP.NET Core Output Caching: Evict Stale Responses by Tag

![cover](cover.png)

Lesson: [Output Caching in ASP.NET Core: Evict Stale Responses by Tag](https://dotnetacademy.dev/lesson/output-caching-in-aspnet-core-evict-stale-responses-by-tag/500)

Output caching stores the response, not your data, so a cached GET keeps serving the old value after a write. Tag the cached responses and evict the tag on the write path:

```csharp
app.MapGet("/price/{sku}", (string sku, PriceBook book) => book.Read(sku))
   .CacheOutput(policy => policy.Tag("prices").AddPolicy<SkuTagPolicy>());

app.MapPut("/price/{sku}", async (string sku, decimal value, PriceBook book, IOutputCacheStore cache, CancellationToken ct) =>
{
    book.Set(sku, value);
    await cache.EvictByTagAsync($"sku:{sku}", ct);
    return Results.NoContent();
});
```

## Requirements

- .NET 11 SDK (11.0.100 or later)

## Projects

| Path | What it is |
| --- | --- |
| `OutputCacheTags/Program.cs` | Minimal API with a cached GET and an evicting PUT; the app calls itself and prints each step |
| `OutputCacheTags/SkuTagPolicy.cs` | An `IOutputCachePolicy` that adds a `sku:{sku}` tag per response |
| `OutputCacheTags/PriceBook.cs` | In-memory price store that counts how often the GET handler really ran |

## Run

```bash
dotnet run --project OutputCacheTags
```
