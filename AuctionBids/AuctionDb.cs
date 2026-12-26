using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AuctionBids;

public class Lot
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public int CurrentPrice { get; set; }
    public string? LeadingBidder { get; set; }
    public Guid Version { get; set; }
}

// No concurrency token: the UPDATE matches on the key only.
public class AuctionDb(string path, bool showSql = false) : DbContext
{
    public DbSet<Lot> Lots => Set<Lot>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseSqlite($"Data Source={path}");
        if (showSql)
        {
            options.LogTo(PrintSql, [RelationalEventId.CommandExecuted]);
        }
    }

    // Print only the SQL text of UPDATE statements, without the two log header lines.
    private static void PrintSql(string message)
    {
        var sql = message.Split('\n').Skip(2).Select(line => line.Trim()).ToArray();
        if (sql.Length > 0 && sql[0].StartsWith("UPDATE"))
        {
            Console.WriteLine("   SQL: " + string.Join(" ", sql));
        }
    }
}

// Same table, but Version is a concurrency token: EF Core adds it to the WHERE clause.
public class GuardedAuctionDb(string path, bool showSql = false) : AuctionDb(path, showSql)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<Lot>()
            .Property(l => l.Version)
            .IsConcurrencyToken();
}
