# Keep Staging Out of Search: Environment-Aware robots.txt and X-Robots-Tag in ASP.NET Core

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[Keep Staging Out of Search: Environment-Aware robots.txt and X-Robots-Tag in ASP.NET Core](https://dotnetacademy.dev/lesson/keep-staging-out-of-search-environment-aware-robotstxt-and-x-robots-tag-in-aspnet-core/501).

```csharp
// Non-production: every response, static files included, says "noindex".
if (!seo.AllowIndexing)
{
    app.Use(async (context, next) =>
    {
        context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
        await next();
    });
}

app.UseStaticFiles();
app.MapGet("/robots.txt", (IOptions<SeoOptions> options) => /* rules per environment */);
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- Nothing else: the demo starts the app on a free local port and calls it with `HttpClient`

## Projects

| Project | What it shows |
| --- | --- |
| `RobotsByEnvironment` | `robots.txt` generated from `SeoOptions` per environment, an `X-Robots-Tag: noindex` middleware for non-production (static files too), a per-endpoint `noindex` filter, and options validation that refuses to start Production with indexing off |

## Run

```bash
dotnet run --project RobotsByEnvironment
```
