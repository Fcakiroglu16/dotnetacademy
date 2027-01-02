using Microsoft.EntityFrameworkCore;

namespace PaymentRetries;

public sealed class LegacyCharge
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
}

public sealed class Charge
{
    public int Id { get; set; }
    public Guid RequestId { get; set; }
    public decimal Amount { get; set; }
}

public sealed class PaymentsDb : DbContext
{
    private readonly string _path;
    private readonly LostCommitAckInterceptor _lostAck;

    public PaymentsDb(string path, LostCommitAckInterceptor lostAck)
    {
        _path = path;
        _lostAck = lostAck;
        // A real payment writes several rows, so SaveChanges always commits a transaction.
        Database.AutoTransactionBehavior = AutoTransactionBehavior.Always;
    }

    public DbSet<LegacyCharge> LegacyCharges => Set<LegacyCharge>();
    public DbSet<Charge> Charges => Set<Charge>();

    protected override void OnConfiguring(DbContextOptionsBuilder options) => options
        .UseSqlite($"Data Source={_path}",
            sqlite => sqlite.ExecutionStrategy(deps => new RetryOnLostAck(deps)))
        .AddInterceptors(_lostAck);

    protected override void OnModelCreating(ModelBuilder model) =>
        model.Entity<Charge>().HasIndex(c => c.RequestId).IsUnique();
}
