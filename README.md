# ASP.NET Core 11 OpenAPI 3.2: QUERY, SSE Item Schemas and Deprecation

![cover](cover.png)

Sample for the lesson [ASP.NET Core 11 OpenAPI 3.2: QUERY, SSE Item Schemas and Deprecation](https://dotnetacademy.dev/lesson/aspnet-core-11-openapi-32-query-sse-item-schemas-and-deprecation/497) on dotnetacademy.dev.

ASP.NET Core 11 writes OpenAPI 3.2 documents by default. This Minimal API publishes a 3.2 document and a 3.1 document side by side and prints where the QUERY operation, the server-sent event item schema and the deprecated flag end up in each.

```csharp
builder.Services.AddOpenApi("v1");
builder.Services.AddOpenApi("v1-legacy", options =>
    options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1);

app.MapMethods("/books/search", ["QUERY"], (BookSearch search) =>
    books.Where(b => b.Author.Contains(search.Author, StringComparison.OrdinalIgnoreCase)));
```

## Requirements

- .NET 11 SDK (built and run with 11.0.100)
- `Microsoft.AspNetCore.OpenApi` 11.0.1

## Projects

| Project | What it shows |
| --- | --- |
| `OpenApi32` | A Minimal API with a QUERY endpoint, an SSE endpoint and an `[Obsolete]` endpoint; it calls itself and prints both OpenAPI documents |

## Run

```bash
dotnet run --project OpenApi32
```
