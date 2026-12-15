using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ShopQueries;

// An in-memory SQLite shop: 50 customers and 5,000 orders. Customer 1 has 20 orders,
// and order 1 has 300 items and 200 notes.
public sealed class ShopDatabase : IDisposable
{
    public const int OrderCount = 5_000;
    public const int BigOrderItems = 300;
    public const int BigOrderNotes = 200;
    public const int CustomerOneOrders = 20;

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public QueryCounter Counter { get; } = new();

    public ShopDatabase()
    {
        _connection.Open();
        using var db = CreateContext();
        db.Database.EnsureCreated();
        Seed(db);
        Counter.Reset();
    }

    public ShopContext CreateContext() =>
        new(new DbContextOptionsBuilder<ShopContext>()
            .UseSqlite(_connection)
            .AddInterceptors(Counter)
            .Options);

    private static void Seed(ShopContext db)
    {
        string[] statuses = ["Pending", "Paid", "Shipped", "Cancelled"];
        var start = new DateTime(2026, 1, 1);

        for (var c = 1; c <= 50; c++) db.Customers.Add(new Customer { Id = c, Name = $"Customer {c}" });

        for (var o = 1; o <= OrderCount; o++)
        {
            var order = new Order
            {
                Id = o,
                // Orders 1-20 belong to customer 1, the rest are spread over customers 2-50.
                CustomerId = o <= CustomerOneOrders ? 1 : 2 + o % 49,
                OrderNumber = $"SO-{o:00000}",
                Status = statuses[o % statuses.Length],
                OrderDate = start.AddHours(o * 1.5),
                Total = 10 + o % 90
            };

            var items = o == 1 ? BigOrderItems : 3;
            for (var i = 1; i <= items; i++)
                order.Items.Add(new OrderItem { ProductName = $"Product {i}", Quantity = 1 + i % 3, UnitPrice = 5 + i % 20 });

            var notes = o == 1 ? BigOrderNotes : 1;
            for (var n = 1; n <= notes; n++)
                order.Notes.Add(new OrderNote { Body = $"Note {n}", CreatedAt = order.OrderDate.AddMinutes(n) });

            db.Orders.Add(order);
        }

        db.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();
}
