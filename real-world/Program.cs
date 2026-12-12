using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

await using var connection = new SqliteConnection("Data Source=:memory:");
await connection.OpenAsync();
var options = new DbContextOptionsBuilder<DispatchDb>().UseSqlite(connection).Options;
await using var db = new DispatchDb(options);
await db.Database.EnsureCreatedAsync();
db.Orders.AddRange(
    new() { Zone = "East", Reference = "SO-090", Priority = 1, Ready = true },
    new() { Zone = "East", Reference = "SO-111", Priority = 3, Ready = true },
    new() { Zone = "East", Reference = "SO-100", Priority = 3, Ready = true },
    new() { Zone = "East", Reference = "SO-001", Priority = 9, Ready = false },
    new() { Zone = "West", Reference = "SO-210", Priority = 2, Ready = true });
await db.SaveChangesAsync();

var queue = db.Orders.Where(order => order.Ready)
    .GroupBy(order => order.Zone)
    .OrderBy(group => group.Key)
    .Select(group => new
    {
        Zone = group.Key,
        Orders = string.Join(", ", group.OrderByDescending(order => order.Priority)
            .ThenBy(order => order.Reference).Select(order => order.Reference))
    });

string sql = queue.ToQueryString();
if (!sql.Contains("group_concat", StringComparison.OrdinalIgnoreCase) ||
    !sql.Contains("', ' ORDER BY", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException($"Expected SQL to order inside group_concat.\n{sql}");

var rows = await queue.ToListAsync();
string[] report = rows.Select(row => $"{row.Zone}: {row.Orders}").ToArray();
if (!report.SequenceEqual(["East: SO-100, SO-111, SO-090", "West: SO-210"]))
    throw new InvalidOperationException("The dispatch queue has an incorrect order.");

foreach (string row in report)
    Console.WriteLine(row);

public sealed class DispatchDb(DbContextOptions<DispatchDb> options) : DbContext(options)
{
    public DbSet<DispatchOrder> Orders => Set<DispatchOrder>();
}

public sealed class DispatchOrder
{
    public int Id { get; set; }
    public string Zone { get; set; } = "";
    public string Reference { get; set; } = "";
    public int Priority { get; set; }
    public bool Ready { get; set; }
}
