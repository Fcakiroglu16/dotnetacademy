using Microsoft.EntityFrameworkCore;

namespace ToolLoans;

public sealed class Loan
{
    public int Id { get; set; }
    public int ToolId { get; set; }
    public string Borrower { get; set; } = "";
    public DateTime? ReturnedOn { get; set; }
}

// The check-then-write version: nothing in the database guards the rule.
public class LendingDb(string path) : DbContext
{
    public DbSet<Loan> Loans => Set<Loan>();

    protected override void OnConfiguring(DbContextOptionsBuilder options) =>
        options.UseSqlite($"Data Source={path}");
}

// Same table, plus the rule written as a filtered unique index.
public sealed class GuardedLendingDb(string path) : LendingDb(path)
{
    protected override void OnModelCreating(ModelBuilder model)
    {
        // At most one open loan per tool. Returned loans are not in the index.
        model.Entity<Loan>()
            .HasIndex(l => l.ToolId)
            .IsUnique()
            .HasFilter("\"ReturnedOn\" IS NULL")
            .HasDatabaseName("IX_Loans_OneOpenLoanPerTool");
    }
}
