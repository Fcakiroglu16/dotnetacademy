using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Logging.ClearProviders();

// "v1" uses the new default, OpenAPI 3.2. "v1-legacy" opts back to 3.1 for older tools.
builder.Services.AddOpenApi("v1");
builder.Services.AddOpenApi("v1-legacy", options =>
    options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1);

var app = builder.Build();
app.MapOpenApi();

Book[] books = [new(1, "Dune", "Herbert"), new(2, "Emma", "Austen"), new(3, "Ulysses", "Joyce")];

// QUERY: safe and idempotent like GET, but the search criteria travel in the body.
app.MapMethods("/books/search", ["QUERY"], (BookSearch search) =>
    books.Where(b => b.Author.Contains(search.Author, StringComparison.OrdinalIgnoreCase)));

// Server-sent events: the document describes each item in the stream.
app.MapGet("/books/stream", (CancellationToken ct) =>
    TypedResults.ServerSentEvents(StreamBooks(books, ct)));

// [Obsolete] marks the operation as deprecated in the document.
app.MapGet("/books/legacy/{id:int}",
    [Obsolete("Use /books/search instead.")] (int id) => books.FirstOrDefault(b => b.Id == id));

await app.StartAsync();
using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

var query = new HttpRequestMessage(new HttpMethod("QUERY"), "/books/search")
{
    Content = JsonContent.Create(new BookSearch("austen"))
};
var found = await (await http.SendAsync(query)).Content.ReadFromJsonAsync<Book[]>();
Console.WriteLine($"QUERY /books/search -> {string.Join(", ", found!.Select(b => b.Title))}");

foreach (var name in new[] { "v1", "v1-legacy" })
{
    var doc = JsonNode.Parse(await http.GetStringAsync($"/openapi/{name}.json"))!;
    DocumentReport.Print(name, doc);
}

await app.StopAsync();

static async IAsyncEnumerable<SseItem<Book>> StreamBooks(
    Book[] books, [EnumeratorCancellation] CancellationToken ct = default)
{
    foreach (var book in books)
    {
        yield return new SseItem<Book>(book) { EventId = book.Id.ToString() };
        await Task.Delay(100, ct);
    }
}

public record Book(int Id, string Title, string Author);
public record BookSearch(string Author);
