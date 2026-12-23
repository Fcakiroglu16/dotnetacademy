using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AuditInterceptor;

public interface IAuditable
{
    DateTimeOffset CreatedAt { get; set; }
    string CreatedBy { get; set; }
    DateTimeOffset UpdatedAt { get; set; }
    string UpdatedBy { get; set; }
}

public enum InvoiceStatus { Draft, Issued, Void }

public sealed class Invoice : IAuditable
{
    public int Id { get; set; }
    public required string Number { get; set; }
    public InvoiceStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
}

// Who is calling. In a web app this is scoped and filled from the token.
public sealed class CurrentUser
{
    public string Name { get; set; } = "";
}

// A clock that moves one minute every time it is read, so the output is stable.
public sealed class StepClock : TimeProvider
{
    private DateTimeOffset _now = new(2026, 12, 23, 10, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now = _now.AddMinutes(1);
}

public sealed class InvoicingContext(SqliteConnection connection, AuditStampInterceptor audit)
    : DbContext
{
    public DbSet<Invoice> Invoices => Set<Invoice>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlite(connection).AddInterceptors(audit);
}
