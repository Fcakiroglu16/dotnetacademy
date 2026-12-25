using System.Diagnostics;
using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SlowQueryTiming;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

// The open connection keeps the in-memory database alive for the whole run.
await using var connection = new SqliteConnection("Data Source=:memory:");
await connection.OpenAsync();

var options = new DbContextOptionsBuilder<ShopContext>()
    .UseSqlite(connection)
    .AddInterceptors(new SlowQueryInterceptor(threshold: TimeSpan.FromMilliseconds(100)))
    .Options;

await using (var setup = new ShopContext(options))
{
    await setup.Database.EnsureCreatedAsync();
    await setup.Database.ExecuteSqlRawAsync("""
        WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n WHERE i < 300000)
        INSERT INTO Orders (Customer, Total)
        SELECT 'customer-' || (i * 7919 % 5000), (i % 997) + 0.99 FROM n;
        """);
}

await Export("1. first page of 20 orders", db => db.Orders.AsNoTracking().Take(20));
await Export("2. full export, no ORDER BY", db => db.Orders.AsNoTracking());
await Export("3. full export, ORDER BY an unindexed column",
    db => db.Orders.AsNoTracking().OrderBy(o => o.Customer).ThenBy(o => o.Total));

async Task Export(string label, Func<ShopContext, IQueryable<Order>> query)
{
    Console.WriteLine(label);
    await using var db = new ShopContext(options);
    var csv = new StringBuilder();
    var rows = 0;
    var caller = Stopwatch.StartNew();

    // Rows stream in one Read() at a time while this loop runs.
    await foreach (var order in query(db).AsAsyncEnumerable())
    {
        csv.Append(order.Id).Append(',').Append(order.Customer).Append(',').Append(order.Total).AppendLine();
        rows++;
    }

    Console.WriteLine($"  caller waited {caller.Elapsed.TotalMilliseconds:N0} ms for {rows:N0} rows");
}
