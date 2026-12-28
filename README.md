# MapStaticAssets: Compressed, Fingerprinted Static Files in ASP.NET Core

![cover](cover.png)

Lesson: [MapStaticAssets in ASP.NET Core: Brotli, ETags and Fingerprinted URLs](https://dotnetacademy.dev/lesson/mapstaticassets-in-aspnet-core-brotli-etags-and-fingerprinted-urls/595)

`MapStaticAssets()` serves `wwwroot` files from a manifest built at build and publish time. Each asset is precompressed (gzip in development, gzip and Brotli at publish), gets a content-based ETag, and gets a fingerprinted URL that is cached for a year. `UseStaticFiles()` does none of that. This sample serves the same 55 KB stylesheet both ways and prints what the browser receives.

```csharp
if (useMapStaticAssets)
{
    app.MapStaticAssets();
}
else
{
    app.UseStaticFiles();
}
```

## Requirements

- .NET 11 SDK (`11.0.100` or later, see `global.json`)
- No NuGet packages

## Projects

| Project | What it shows |
| --- | --- |
| `StaticAssets` | Starts the same app with `UseStaticFiles()` and with `MapStaticAssets()`, requests `css/site.css` with `Accept-Encoding: br, gzip`, lists the asset endpoints and requests the fingerprinted URL |

## Run

Published output (gzip and Brotli, production cache headers). Run it from the publish folder: the content root must contain `wwwroot`.

```bash
dotnet publish StaticAssets -c Release -o out
cd out && dotnet StaticAssets.dll
```

Development build (gzip only, caching turned off):

```bash
dotnet run --project StaticAssets
```
