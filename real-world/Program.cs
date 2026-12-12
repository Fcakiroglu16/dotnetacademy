using Microsoft.AspNetCore.TestHost;
using System.Net;
using System.Text.Json;

var builder = WebApplication.CreateBuilder();
bool serve = args is ["--serve"];
if (!serve)
{
    builder.Logging.ClearProviders();
    builder.WebHost.UseTestServer();
}

builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
await using var app = builder.Build();
Shipment[] shipments = [new("S-104", "ready"), new("S-105", "in-transit"), new("S-106", "pending")];

app.MapGet("/shipments", IResult (int pageSize) =>
{
    if (pageSize is < 1 or > 50)
        return Results.Problem(title: "Page size is outside the supported range", statusCode: 422,
            extensions: new Dictionary<string, object?> { ["code"] = "unsupported_page_size" });

    return Results.Ok(shipments.Take(pageSize).ToArray());
})
.AddEndpointFilter(async (context, next) =>
{
    object? result = await next(context);
    if (context.HttpContext.Response.StatusCode != StatusCodes.Status400BadRequest)
        return result;

    return Results.Problem(title: "Page size must be a whole number", statusCode: 400,
        extensions: new Dictionary<string, object?> { ["code"] = "invalid_query_parameter" });
});

if (serve)
{
    await app.RunAsync();
    return;
}

await app.StartAsync();
using HttpClient client = app.GetTestClient();
using HttpResponseMessage valid = await client.GetAsync("/shipments?pageSize=2");
using JsonDocument page = JsonDocument.Parse(await valid.Content.ReadAsStringAsync());
if (valid.StatusCode != HttpStatusCode.OK || page.RootElement.GetArrayLength() != 2 ||
    page.RootElement[0].GetProperty("id").GetString() != "S-104")
    throw new InvalidOperationException("The shipments page did not match the request.");

Console.WriteLine("200 shipment page");
await AssertProblemAsync(client, "/shipments?pageSize=two", HttpStatusCode.BadRequest,
    "invalid_query_parameter");
await AssertProblemAsync(client, "/shipments?pageSize=51", HttpStatusCode.UnprocessableEntity,
    "unsupported_page_size");

static async Task AssertProblemAsync(HttpClient client, string path, HttpStatusCode status, string code)
{
    using HttpResponseMessage response = await client.GetAsync(path);
    using JsonDocument body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    if (response.StatusCode != status || response.Content.Headers.ContentType?.MediaType != "application/problem+json" ||
        body.RootElement.GetProperty("code").GetString() != code)
        throw new InvalidOperationException($"Unexpected problem response for {path}.");

    Console.WriteLine($"{(int)status} {code}");
}

public sealed record Shipment(string Id, string State);
