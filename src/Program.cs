using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

await using var connection = new SqliteConnection("Data Source=:memory:");
await connection.OpenAsync();

var options = new DbContextOptionsBuilder<TagDb>().UseSqlite(connection).Options;
await using var db = new TagDb(options);
await db.Database.EnsureCreatedAsync();
db.Tags.AddRange(new Tag { Name = "zeta" }, new Tag { Name = "alpha" },
    new Tag { BoardId = 2, Name = "beta" });
await db.SaveChangesAsync();

var query = db.Tags.GroupBy(tag => tag.BoardId)
    .OrderBy(group => group.Key)
    .Select(group => new
    {
        BoardId = group.Key,
        Tags = string.Join(", ", group.OrderBy(tag => tag.Name).Select(tag => tag.Name))
    });

string sql = query.ToQueryString();
if (!sql.Contains("group_concat", StringComparison.OrdinalIgnoreCase) ||
    !sql.Contains("', ' ORDER BY", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException($"SQLite did not order inside the aggregate.\n{sql}");

var rows = await query.ToListAsync();
string[] report = rows.Select(row => $"{row.BoardId}: {row.Tags}").ToArray();
if (!report.SequenceEqual(["1: alpha, zeta", "2: beta"]))
    throw new InvalidOperationException("Unexpected aggregation result.");

Console.WriteLine(string.Join(Environment.NewLine, report));

public sealed class TagDb(DbContextOptions<TagDb> options) : DbContext(options)
{
    public DbSet<Tag> Tags => Set<Tag>();
}

public sealed class Tag
{
    public int Id { get; set; }
    public int BoardId { get; set; } = 1;
    public string Name { get; set; } = "";
}
