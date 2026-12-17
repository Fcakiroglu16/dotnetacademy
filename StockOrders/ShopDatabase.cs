using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace StockOrders;

public sealed record ShopState(int Lamps, int Shades, int Orders, int Lines)
{
    public override string ToString() =>
        $"lamps={Lamps}, shades={Shades}, orders={Orders}, lines={Lines}";
}

// One SQLite file per scenario, seeded with 5 desk lamps and 1 lamp shade.
public sealed class ShopDatabase : IDisposable
{
    public const int Lamp = 1;
    public const int Shade = 2;

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"shop-{Guid.NewGuid():N}.db");

    private ShopDatabase() { }

    public static async Task<ShopDatabase> CreateAsync()
    {
        var shop = new ShopDatabase();
        await using var db = shop.NewContext();
        await db.Database.EnsureCreatedAsync();
        db.Products.AddRange(
            new Product { Id = Lamp, Name = "Desk lamp", OnHand = 5 },
            new Product { Id = Shade, Name = "Lamp shade", OnHand = 1 });
        await db.SaveChangesAsync();
        return shop;
    }

    // Every caller gets its own context and its own connection, like separate requests.
    public ShopDb NewContext() =>
        new(new DbContextOptionsBuilder<ShopDb>().UseSqlite($"Data Source={_path}").Options);

    // Reads committed state through a fresh context, so nothing cached can hide a write.
    public async Task<ShopState> StateAsync()
    {
        await using var db = NewContext();
        return new ShopState(
            Lamps: await db.Products.Where(p => p.Id == Lamp).Select(p => p.OnHand).SingleAsync(),
            Shades: await db.Products.Where(p => p.Id == Shade).Select(p => p.OnHand).SingleAsync(),
            Orders: await db.Orders.CountAsync(),
            Lines: await db.OrderLines.CountAsync());
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_path);
    }
}
