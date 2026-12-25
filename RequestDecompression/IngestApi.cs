namespace RequestDecompression;

public sealed record Reading(string Sensor, double Value);

public static class IngestApi
{
    public static async Task<WebApplication> StartAsync(bool decompressRequests)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        // The limit applies to the decompressed body too, which stops decompression bombs.
        builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 64 * 1024);

        if (decompressRequests)
        {
            builder.Services.AddRequestDecompression(); // br, deflate, gzip and, in .NET 11, zstd
        }

        var app = builder.Build();

        if (decompressRequests)
        {
            app.UseRequestDecompression(); // before anything that reads the body
        }

        app.MapPost("/ingest", (Reading[] readings) =>
            Results.Ok($"stored {readings.Length} readings, average {readings.Average(r => r.Value):F1}"));

        await app.StartAsync();
        return app;
    }
}
