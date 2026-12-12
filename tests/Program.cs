using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;
using System.Net;

await using var app = SampleApp.Build([], builder =>
{
    builder.Logging.ClearProviders();
    builder.WebHost.UseTestServer();
});
await app.StartAsync();
using var client = app.GetTestClient();

using var json = await client.GetAsync("/report");
using var plain = await client.GetAsync("/report?plain=true");
string jsonBody = await json.Content.ReadAsStringAsync();
string plainBody = await plain.Content.ReadAsStringAsync();

if (json.StatusCode != HttpStatusCode.OK || jsonBody != """{"status":"ready"}""" ||
    json.Content.Headers.ContentType?.MediaType != "application/json" ||
    plain.StatusCode != HttpStatusCode.OK || plainBody != "ready" ||
    plain.Content.Headers.ContentType?.MediaType != "text/plain")
{
    throw new InvalidOperationException("Unexpected report responses.");
}

using JsonDocument document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
JsonElement content = document.RootElement.GetProperty("paths").GetProperty("/report")
    .GetProperty("get").GetProperty("responses").GetProperty("200").GetProperty("content");

if (!content.TryGetProperty("application/json", out _) ||
    !content.TryGetProperty("text/plain", out _))
{
    throw new InvalidOperationException("OpenAPI omitted a media type.");
}

Console.WriteLine("200 application/json");
Console.WriteLine("200 text/plain");
Console.WriteLine("OpenAPI 200 declares both media types.");
