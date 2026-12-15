using System.Globalization;
using ShopQueries;

using var shop = new ShopDatabase();
var from = new DateTime(2026, 6, 1);

await Compare("Order detail (order 1)",
    db => new SlowOrderQueries(db).GetOrderDetailAsync(1),
    db => new FastOrderQueries(db).GetOrderDetailAsync(1),
    d => $"{d!.Items.Count} items, {d.Notes.Count} notes");

await Compare("Search (Paid since June)",
    db => new SlowOrderQueries(db).SearchAsync("Paid", from),
    db => new FastOrderQueries(db).SearchAsync("Paid", from),
    r => $"{r.Count} orders");

await Compare("Summaries (customer 1)",
    db => new SlowOrderQueries(db).GetOrderSummariesAsync(1),
    db => new FastOrderQueries(db).GetOrderSummariesAsync(1),
    r => $"{r.Count} orders, {r.Sum(s => s.ItemCount)} items");

// The last query run was the fast summaries query: show the SQL EF Core sent for it.
Console.WriteLine();
Console.WriteLine("SQL of the fast summaries query:");
Console.WriteLine(shop.Counter.Sql.Single());

async Task Compare<T>(string name, Func<ShopContext, Task<T>> slow, Func<ShopContext, Task<T>> fast, Func<T, string> describe)
{
    Console.WriteLine(name);
    foreach (var (label, query) in new[] { ("slow", slow), ("fast", fast) })
    {
        await using var db = shop.CreateContext();
        shop.Counter.Reset();
        var result = await query(db);
        Console.WriteLine($"  {label}: {shop.Counter.CommandCount,2} commands, {shop.Counter.RowsRead.ToString("N0", CultureInfo.InvariantCulture),6} rows read -> {describe(result)}");
    }
}
