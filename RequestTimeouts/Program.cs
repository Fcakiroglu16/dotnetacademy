using System.Text.Json;
using Microsoft.AspNetCore.Http.Timeouts;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:5187");
builder.Logging.ClearProviders();
builder.Services.AddSingleton<Warehouse>();

builder.Services.AddRequestTimeouts(options =>
    options.AddPolicy("fast", new RequestTimeoutPolicy
    {
        Timeout = TimeSpan.FromMilliseconds(300),
        TimeoutStatusCode = StatusCodes.Status504GatewayTimeout
    }));

var app = builder.Build();
app.UseRequestTimeouts();

// 1. Ignores the token: the timeout fires, nobody listens, the client gets 200.
app.MapGet("/ignore", async (Warehouse warehouse) =>
        Results.Ok(await warehouse.ReadAsync("ignore", CancellationToken.None)))
    .WithRequestTimeout("fast");

// 2. Flows the token: the warehouse stops and the middleware answers 504.
app.MapGet("/flow", async (Warehouse warehouse, CancellationToken token) =>
        Results.Ok(await warehouse.ReadAsync("flow", token)))
    .WithRequestTimeout("fast");

// 3. Response already started: the status cannot change, the body is cut off.
app.MapGet("/started", async (HttpContext context, Warehouse warehouse, CancellationToken token) =>
    {
        await context.Response.WriteAsync("partial;", token);
        await context.Response.Body.FlushAsync(token);
        var level = await warehouse.ReadAsync("started", token);
        await context.Response.WriteAsync(level.ToString(), token);
    })
    .WithRequestTimeout("fast");

// 4. The dependency gets its own, shorter budget, linked to the request token.
app.MapGet("/budget", async (Warehouse warehouse, CancellationToken requestToken) =>
    {
        using var budget = new CancellationTokenSource(TimeSpan.FromMilliseconds(150));
        using var either = CancellationTokenSource.CreateLinkedTokenSource(requestToken, budget.Token);
        try
        {
            return Results.Ok(await warehouse.ReadAsync("budget", either.Token));
        }
        catch (OperationCanceledException) when (budget.IsCancellationRequested && !requestToken.IsCancellationRequested)
        {
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "The warehouse did not answer within 150 ms.");
        }
    })
    .WithRequestTimeout("fast");

await app.StartAsync();

using var client = new HttpClient { BaseAddress = new Uri("http://127.0.0.1:5187") };
foreach (var path in new[] { "/ignore", "/flow", "/started", "/budget" })
{
    Console.WriteLine($"GET {path}");
    using var response = await client.GetAsync(path, HttpCompletionOption.ResponseHeadersRead);
    Console.WriteLine($"  client: status {(int)response.StatusCode}");
    try
    {
        var body = await response.Content.ReadAsStringAsync();
        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
            body = JsonDocument.Parse(body).RootElement.GetProperty("title").GetString()!;
        Console.WriteLine($"  client: body \"{body}\"");
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"  client: body read failed ({ex.InnerException?.GetType().Name ?? ex.GetType().Name})");
    }

    await Task.Delay(1000); // let the warehouse report before the next call
}

await app.StopAsync();
