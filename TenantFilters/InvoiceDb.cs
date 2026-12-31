using Microsoft.EntityFrameworkCore;

namespace TenantFilters;

public static class Filters
{
    public const string SoftDelete = "SoftDelete";
    public const string Tenant = "Tenant";
}

public class Invoice
{
    public int Id { get; set; }
    public required string TenantId { get; set; }
    public required string Number { get; set; }
    public bool IsDeleted { get; set; }
}

public class InvoiceDb(DbContextOptions<InvoiceDb> options, string tenantId) : DbContext(options)
{
    public string TenantId { get; } = tenantId;

    public DbSet<Invoice> Invoices => Set<Invoice>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Invoice>()
            .HasQueryFilter(Filters.SoftDelete, i => !i.IsDeleted)
            .HasQueryFilter(Filters.Tenant, i => i.TenantId == TenantId);
    }
}
