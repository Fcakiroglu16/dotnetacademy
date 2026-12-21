using Microsoft.Extensions.Options;
using RobotsByEnvironment;

foreach (var environment in new[] { "Staging", "Production" })
{
    await using var app = SeoApp.Build(environment);
    await app.StartAsync();
    using var http = new HttpClient { BaseAddress = app.BaseAddress() };

    Console.WriteLine($"=== {environment} ===");
    foreach (var path in new[] { "/robots.txt", "/", "/logo.svg", "/search?q=shoes" })
    {
        using var response = await http.GetAsync(path);
        var tag = response.Headers.TryGetValues("X-Robots-Tag", out var values)
            ? string.Join(", ", values)
            : "(none)";
        Console.WriteLine($"GET {path,-16} {(int)response.StatusCode}  X-Robots-Tag: {tag}");
        if (path == "/robots.txt")
        {
            foreach (var line in (await response.Content.ReadAsStringAsync()).Split('\n'))
            {
                Console.WriteLine($"    | {line}");
            }
        }
    }

    await app.StopAsync();
}

Console.WriteLine("=== Production with AllowIndexing=false ===");
try
{
    await using var broken = SeoApp.Build("Production", new() { ["Seo:AllowIndexing"] = "false" });
    await broken.StartAsync();
    Console.WriteLine("Started (this should not happen)");
}
catch (OptionsValidationException ex)
{
    Console.WriteLine($"Startup refused: {ex.Message}");
}
