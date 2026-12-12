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

using var valid = await client.GetAsync("/orders?limit=3");
string validBody = await valid.Content.ReadAsStringAsync();
using var invalid = await client.GetAsync("/orders?limit=bad");
string invalidBody = await invalid.Content.ReadAsStringAsync();

if (valid.StatusCode != HttpStatusCode.OK || validBody != """{"limit":3}""" ||
    invalid.StatusCode != HttpStatusCode.BadRequest ||
    invalidBody != """{"error":"A numeric limit is required."}""")
{
    throw new InvalidOperationException($"Unexpected responses: {validBody}, {invalidBody}");
}

Console.WriteLine($"200 {validBody}");
Console.WriteLine($"400 {invalidBody}");
