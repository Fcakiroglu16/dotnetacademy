using Microsoft.Extensions.Options;

namespace RobotsByEnvironment;

public static class SeoApp
{
    public static WebApplication Build(string environment, Dictionary<string, string?>? overrides = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = environment,
            ContentRootPath = AppContext.BaseDirectory,
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Configuration.AddInMemoryCollection(overrides ?? []);

        builder.Services.AddOptions<SeoOptions>()
            .BindConfiguration("Seo")
            .Validate(o => !builder.Environment.IsProduction() || o.AllowIndexing,
                "Production must allow indexing.")
            .ValidateOnStart();

        var app = builder.Build();
        var seo = app.Services.GetRequiredService<IOptions<SeoOptions>>().Value;

        // Runs before UseStaticFiles, so images and PDFs get the header too.
        if (!seo.AllowIndexing)
        {
            app.Use(async (context, next) =>
            {
                context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
                await next();
            });
        }

        app.UseStaticFiles();

        app.MapGet("/robots.txt", (IOptions<SeoOptions> options) =>
        {
            var s = options.Value;
            var body = s.AllowIndexing
                ? $"""
                  User-agent: *
                  Disallow: /account/

                  Sitemap: {s.CanonicalHost.TrimEnd('/')}/sitemap.xml
                  """
                : """
                  # Not production: crawling stays open so crawlers can read the noindex header.
                  User-agent: *
                  Allow: /
                  """;
            return Results.Text(body, "text/plain");
        });

        app.MapGet("/", () => "Home page");

        // Crawlable, but never listed in results, in every environment.
        app.MapGet("/search", (string? q) => $"Results for '{q}'")
            .AddEndpointFilter(async (context, next) =>
            {
                context.HttpContext.Response.Headers.TryAdd("X-Robots-Tag", "noindex");
                return await next(context);
            });

        return app;
    }

    public static Uri BaseAddress(this WebApplication app) => new(app.Urls.First());
}
