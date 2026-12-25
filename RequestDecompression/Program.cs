using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using RequestDecompression;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

Reading[] batch = [.. Enumerable.Range(1, 500).Select(i => new Reading($"sensor-{i % 10}", 20 + i % 7))];
byte[] json = JsonSerializer.SerializeToUtf8Bytes(batch, JsonSerializerOptions.Web);
byte[] bomb = Encoding.UTF8.GetBytes("[" + new string(' ', 5_000_000) + "]");

await using (var plain = await IngestApi.StartAsync(decompressRequests: false))
{
    Console.WriteLine("Without UseRequestDecompression");
    await Send(plain, "identity", json);
    await Send(plain, "gzip", json);
}

await using (var api = await IngestApi.StartAsync(decompressRequests: true))
{
    Console.WriteLine("With UseRequestDecompression");
    await Send(api, "gzip", json);
    await Send(api, "zstd", json);
    await Send(api, "gzip", bomb);
}

static async Task Send(WebApplication app, string encoding, byte[] body)
{
    using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
    var payload = Compress(body, encoding);
    using var content = new ByteArrayContent(payload);
    content.Headers.ContentType = new("application/json");
    if (encoding != "identity")
    {
        content.Headers.ContentEncoding.Add(encoding);
    }

    using var response = await http.PostAsync("/ingest", content);
    var text = await response.Content.ReadAsStringAsync();
    Console.WriteLine($"  {encoding,-8} {body.Length,9:N0} -> {payload.Length,7:N0} bytes: " +
        $"{(int)response.StatusCode} {(text.Length > 60 ? text[..60] + "..." : text)}");
}

static byte[] Compress(byte[] body, string encoding)
{
    if (encoding == "identity")
    {
        return body;
    }

    using var output = new MemoryStream();
    using (Stream compressor = encoding switch
    {
        "gzip" => new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true),
        "zstd" => new ZstandardStream(output, CompressionMode.Compress, leaveOpen: true),
        _ => throw new ArgumentException(encoding),
    })
    {
        compressor.Write(body);
    }

    return output.ToArray();
}
