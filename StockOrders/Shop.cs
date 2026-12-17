using Microsoft.EntityFrameworkCore;

namespace StockOrders;

public sealed class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int OnHand { get; set; }
}

public sealed class Order
{
    public int Id { get; set; }
    public required string Reference { get; set; }
    public List<OrderLine> Lines { get; } = [];
}

public sealed class OrderLine
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}

public sealed class ShopDb(DbContextOptions<ShopDb> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // The database, not the C# code, has the final word on stock.
        modelBuilder.Entity<Product>().ToTable(table =>
            table.HasCheckConstraint("CK_Products_OnHand_NotNegative", "\"OnHand\" >= 0"));

        // One order per reference, so a repeated request fails instead of duplicating.
        modelBuilder.Entity<Order>().HasIndex(order => order.Reference).IsUnique();

        modelBuilder.Entity<OrderLine>()
            .HasOne<Product>().WithMany().HasForeignKey(line => line.ProductId);
    }
}
