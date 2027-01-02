using System.IO.Compression;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.TestHost;

namespace CompressionDefaults;

public sealed record Order(int Id, string Customer, string Status, decimal Total, DateOnly Placed);

public static class OrdersApi
{
    private static readonly Order[] Orders = Enumerable.Range(1, 1200)
        .Select(i => new Order(
            i,
            $"customer-{i % 97:D3}@example.com",
            i % 3 == 0 ? "shipped" : "pending",
            10 + i % 250 * 1.25m,
            new DateOnly(2026, 12, 1).AddDays(i % 30)))
        .ToArray();

    public static async Task<WebApplication> StartAsync(
        bool? enableForHttps = null,
        CompressionLevel? brotliLevel = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();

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

        // Trust X-Forwarded-Proto the way an app behind a TLS-terminating proxy does.
        builder.Services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedProto;
            o.KnownIPNetworks.Clear();
            o.KnownProxies.Clear();
        });

        var app = builder.Build();
        app.UseForwardedHeaders();
        app.UseResponseCompression();
        app.MapGet("/orders", () => Orders);

        await app.StartAsync();
        return app;
    }
}
