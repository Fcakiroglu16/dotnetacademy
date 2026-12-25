using Microsoft.EntityFrameworkCore;

namespace SlowQueryTiming;

public sealed class Order
{
    public int Id { get; set; }
    public required string Customer { get; set; }
    public double Total { get; set; }
}

public sealed class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
}
