using System.IO.Compression;
using CompressionDefaults;
using Microsoft.AspNetCore.TestHost;

Console.WriteLine($"{"Scenario",-44} {"Encoding",-9} {"Bytes",8}");

await Measure("1) defaults, plain HTTP", "http://localhost");
await Measure("2) defaults, HTTPS", "https://localhost");
await Measure("3) defaults, HTTP behind a TLS proxy", "http://localhost", viaTlsProxy: true);
await Measure("4) EnableForHttps = true, HTTPS", "https://localhost", enableForHttps: true);
await Measure("5) EnableForHttps + Brotli Optimal, HTTPS", "https://localhost",
    enableForHttps: true, brotliLevel: CompressionLevel.Optimal);

static async Task Measure(
    string scenario,
    string baseAddress,
    bool viaTlsProxy = false,
    bool? enableForHttps = null,
    CompressionLevel? brotliLevel = null)
{
    await using var app = await OrdersApi.StartAsync(enableForHttps, brotliLevel);
    var client = app.GetTestClient();
    client.BaseAddress = new Uri(baseAddress);

    using var request = new HttpRequestMessage(HttpMethod.Get, "/orders");
    request.Headers.Add("Accept-Encoding", "br, gzip");
    if (viaTlsProxy)
    {
        request.Headers.Add("X-Forwarded-Proto", "https");
    }

    using var response = await client.SendAsync(request);
    var body = await response.Content.ReadAsByteArrayAsync();
    var encoding = response.Content.Headers.ContentEncoding.FirstOrDefault() ?? "none";

    Console.WriteLine($"{scenario,-44} {encoding,-9} {body.Length,8}");
}
