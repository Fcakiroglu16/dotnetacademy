# ASP.NET Core Response Compression Over HTTPS: Two Silent Defaults

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[ASP.NET Core Response Compression Over HTTPS: Two Silent Defaults](https://dotnetacademy.dev/lesson/aspnet-core-response-compression-over-https-two-silent-defaults/648).

```csharp
builder.Services.AddResponseCompression(options =>
{
    if (enableForHttps is bool enable)
    {
        options.EnableForHttps = enable;
    }
});

if (brotliLevel is CompressionLevel level)
{
    builder.Services.Configure<BrotliCompressionProviderOptions>(o => o.Level = level);
}
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- `Microsoft.AspNetCore.TestHost` 11.0.1 (in-memory hosting only)
- No certificate, network or Docker: every scenario runs on an in-memory `TestServer`

## Projects

| Project | What it shows |
| --- | --- |
| `CompressionDefaults` | A minimal API returning 1,200 orders as JSON, measured in five scenarios: plain HTTP, HTTPS, HTTP behind a TLS proxy (`X-Forwarded-Proto`), `EnableForHttps = true`, and Brotli at `CompressionLevel.Optimal` |

## Run

```bash
dotnet run --project CompressionDefaults
```
