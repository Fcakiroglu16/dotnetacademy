using System.Globalization;
using Microsoft.AspNetCore.OutputCaching;
using OutputCacheTags;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture; // same output on every machine

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.WebHost.UseUrls("http://127.0.0.1:0"); // any free port
builder.Services.AddOutputCache();
builder.Services.AddSingleton<PriceBook>();

var app = builder.Build();
app.UseOutputCache();

// Read path: cached, tagged "prices" and "sku:{sku}".
app.MapGet("/price/{sku}", (string sku, PriceBook book) => book.Read(sku))
   .CacheOutput(policy => policy.Tag("prices").AddPolicy<SkuTagPolicy>());

// Write path: save the new price, then evict only that SKU's cached responses.
app.MapPut("/price/{sku}", async (string sku, decimal value, PriceBook book, IOutputCacheStore cache, CancellationToken ct) =>
{
    book.Set(sku, value);
    await cache.EvictByTagAsync($"sku:{sku}", ct);
    return Results.NoContent();
});

await app.StartAsync();

// The app calls itself so the whole story prints in one run.
using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
var book = app.Services.GetRequiredService<PriceBook>();
var cache = app.Services.GetRequiredService<IOutputCacheStore>();

async Task Get(string step, string sku)
{
    var quote = await http.GetFromJsonAsync<Quote>($"/price/{sku}");
    Console.WriteLine($"{step,-30} {sku} = {quote!.Price,5}   handler runs: {book.Reads}");
}

await Get("1. first request (miss)", "A");
await Get("2. same request (hit)", "A");
await Get("3. other SKU (miss)", "B");

book.Set("A", 12.49m); // a write that forgets the cache
await Get("4. changed, no eviction", "A");

await http.PutAsync("/price/A?value=13.99", null);
await Get("5. after PUT (evicted)", "A");
await Get("6. B untouched (hit)", "B");

await cache.EvictByTagAsync("prices", default); // e.g. after a bulk price import
await Get("7. after evicting 'prices'", "A");
await Get("8. after evicting 'prices'", "B");

await app.StopAsync();
