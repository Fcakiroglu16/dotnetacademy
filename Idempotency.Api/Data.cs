using Microsoft.EntityFrameworkCore;

namespace Idempotency.Api;

public sealed class Order
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = "";
    public string Product { get; set; } = "";
    public int Quantity { get; set; }
    public DateTime CreatedAt { get; set; }
}

public enum IdempotencyStatus
{
    InProgress,
    Completed,
}

/// <summary>One row per (user, Idempotency-Key): the request it belongs to and, once finished, the response to replay.</summary>
public sealed class IdempotencyRecord
{
    public long Id { get; set; }
    public string UserId { get; set; } = "";
    public string Key { get; set; } = "";
    public string RequestHash { get; set; } = "";
    public IdempotencyStatus Status { get; set; }
    public int? ResponseStatusCode { get; set; }
    public string? ResponseBody { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public sealed class OrdersDb(DbContextOptions<OrdersDb> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<IdempotencyRecord>(entity =>
        {
            entity.Property(r => r.UserId).HasMaxLength(100);
            entity.Property(r => r.Key).HasMaxLength(100);
            entity.Property(r => r.Status).HasConversion<string>();

            // The database, not application code, decides which of two concurrent requests owns a key.
            entity.HasIndex(r => new { r.UserId, r.Key }).IsUnique();
        });
    }
}
