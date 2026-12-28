using System.Net.Http.Headers;

await using (var app = await StartAsync(useMapStaticAssets: false))
{
    Console.WriteLine("UseStaticFiles()");
    await Fetch(app, "/css/site.css");
}

await using (var app = await StartAsync(useMapStaticAssets: true))
{
    Console.WriteLine("MapStaticAssets()");
    await Fetch(app, "/css/site.css");

    string[] routes = [.. AssetRoutes(app, "site")];
    foreach (var route in routes)
    {
        Console.WriteLine($"  endpoint: {route}");
    }

    // The fingerprinted URL carries a content hash, so it can be cached for a year.
    string fingerprinted = routes.First(r => r.EndsWith(".css") && r != "css/site.css");
    await Fetch(app, "/" + fingerprinted);
}

static async Task<WebApplication> StartAsync(bool useMapStaticAssets)
{
    var builder = WebApplication.CreateBuilder();
    builder.Logging.ClearProviders();
    builder.WebHost.UseUrls("http://127.0.0.1:0");
    var app = builder.Build();

    if (useMapStaticAssets)
    {
        app.MapStaticAssets();
    }
    else
    {
        app.UseStaticFiles();
    }

    await app.StartAsync();
    return app;
}

static async Task Fetch(WebApplication app, string path)
{
    using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
    using var request = new HttpRequestMessage(HttpMethod.Get, path);
    request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("br"));
    request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("gzip"));

    using var response = await http.SendAsync(request);
    byte[] body = await response.Content.ReadAsByteArrayAsync();

    Console.WriteLine($"  GET {path} -> {(int)response.StatusCode}, {body.Length:N0} bytes");
    Console.WriteLine($"  Content-Encoding: {string.Join(",", response.Content.Headers.ContentEncoding) switch { "" => "(none)", var e => e }}");
    Console.WriteLine($"  Cache-Control:    {response.Headers.CacheControl?.ToString() ?? "(none)"}");
    Console.WriteLine($"  ETag:             {response.Headers.ETag?.ToString() ?? "(none)"}");
}

static IEnumerable<string> AssetRoutes(WebApplication app, string name) =>
    ((IEndpointRouteBuilder)app).DataSources
        .SelectMany(source => source.Endpoints)
        .OfType<RouteEndpoint>()
        .Select(e => e.RoutePattern.RawText ?? "")
        .Where(route => route.Contains(name))
        .Distinct()
        .Order();
