# ASP.NET Core 11 Request Decompression: Accept gzip and zstd Uploads

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[ASP.NET Core 11 Request Decompression: Accept gzip and zstd Uploads](https://dotnetacademy.dev/lesson/aspnet-core-11-request-decompression-accept-gzip-and-zstd-uploads/510).

```csharp
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 64 * 1024);
builder.Services.AddRequestDecompression(); // br, deflate, gzip and, in .NET 11, zstd
app.UseRequestDecompression(); // before anything that reads the body
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- No NuGet packages: the middleware ships with ASP.NET Core, `ZstandardStream` with .NET 11

## Projects

| Project | What it shows |
| --- | --- |
| `RequestDecompression` | A minimal API ingest endpoint started with and without `UseRequestDecompression`, a client that sends plain, gzip and zstd JSON bodies, and a 4.9 KB gzip upload that expands to 5 MB and is refused with 413 |

## Run

```bash
dotnet run --project RequestDecompression
```
