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

builder.Services.AddOpenApi();
await using var app = builder.Build();
app.MapOpenApi();
StockRow[] stock = [new("CH-01", 12), new("CH-02", 4)];

app.MapGet("/inventory/export", IResult (bool? csv) =>
        csv is true
            ? Results.Text(ToCsv(stock), "text/csv")
            : Results.Ok(stock))
    .Produces<StockRow[]>(StatusCodes.Status200OK, "application/json")
    .Produces<string>(StatusCodes.Status200OK, "text/csv");

if (serve)
{
    await app.RunAsync();
    return;
}

await app.StartAsync();
using HttpClient client = app.GetTestClient();
using HttpResponseMessage json = await client.GetAsync("/inventory/export");
using HttpResponseMessage csvResponse = await client.GetAsync("/inventory/export?csv=true");
using JsonDocument jsonBody = JsonDocument.Parse(await json.Content.ReadAsStringAsync());
string csvBody = await csvResponse.Content.ReadAsStringAsync();

if (json.StatusCode != HttpStatusCode.OK || json.Content.Headers.ContentType?.MediaType != "application/json" ||
    jsonBody.RootElement.GetArrayLength() != 2 || jsonBody.RootElement[0].GetProperty("sku").GetString() != "CH-01" ||
    csvResponse.StatusCode != HttpStatusCode.OK || csvResponse.Content.Headers.ContentType?.MediaType != "text/csv" ||
    csvBody != "sku,quantity\r\n\"CH-01\",12\r\n\"CH-02\",4\r\n")
    throw new InvalidOperationException("The export did not match its expected representations.");

using JsonDocument openApi = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
JsonElement response = openApi.RootElement.GetProperty("paths").GetProperty("/inventory/export")
    .GetProperty("get").GetProperty("responses").GetProperty("200").GetProperty("content");
if (!response.TryGetProperty("application/json", out _) || !response.TryGetProperty("text/csv", out _))
    throw new InvalidOperationException("The OpenAPI response is missing a media type.");

Console.WriteLine("200 application/json: 2 stock rows");
Console.WriteLine("200 text/csv: 2 stock rows");
Console.WriteLine("OpenAPI declares JSON and CSV.");

static string ToCsv(IEnumerable<StockRow> rows) => "sku,quantity\r\n" +
    string.Concat(rows.Select(row => FormattableString.Invariant($"\"{row.Sku.Replace("\"", "\"\"")}\",{row.Quantity}\r\n")));

public sealed record StockRow(string Sku, int Quantity);
