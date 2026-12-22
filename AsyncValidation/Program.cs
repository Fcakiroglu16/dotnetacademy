using System.Net.Http.Json;
using System.Text.Json;
using AsyncValidation;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Logging.ClearProviders();

builder.Services.AddSingleton<WorkshopStore>();
builder.Services.AddValidation();

var app = builder.Build();

// No validation code here: the handler only runs when every rule passed.
app.MapPost("/bookings", (BookSeat request, WorkshopStore store) =>
{
    store.Add(request.Email!, request.WorkshopCode!, request.Seats);
    return Results.Created($"/bookings/{request.Email}", request);
});

await app.StartAsync();
var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
using var http = new HttpClient { BaseAddress = new Uri(address) };
var store = app.Services.GetRequiredService<WorkshopStore>();

await Send("1) Valid booking", new { Email = "grace@example.com", WorkshopCode = "AOT-101", Seats = 2 });
await Send("2) Email already booked", new { Email = "ada@example.com", WorkshopCode = "AOT-101", Seats = 1 });
await Send("3) Not enough seats left", new { Email = "alan@example.com", WorkshopCode = "EF-201", Seats = 2 });
await Send("4) Closed workshop", new { Email = "joan@example.com", WorkshopCode = "OLD-001", Seats = 1 });
await Send("5) Bad seats + booked email + closed", new { Email = "ada@example.com", WorkshopCode = "OLD-001", Seats = 9 });

await app.StopAsync();

async Task Send(string label, object body)
{
    var before = store.Queries;
    using var response = await http.PostAsJsonAsync("/bookings", body);
    Console.WriteLine($"{label}: {(int)response.StatusCode}, lookups: {store.Queries - before}");

    if (!response.IsSuccessStatusCode)
    {
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        foreach (var (field, errors) in problem!.Errors)
            Console.WriteLine($"   {field}: {string.Join(" | ", errors)}");
    }
}
