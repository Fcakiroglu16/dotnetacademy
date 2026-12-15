using Microsoft.EntityFrameworkCore;

namespace ShopQueries;

// Three queries that pass a code review and work on a small table, but scale badly.
public class SlowOrderQueries(ShopContext db)
{
    // Cartesian explosion: two collection includes in one query join every item with every note.
    public async Task<OrderDetailDto?> GetOrderDetailAsync(int id)
    {
        var order = await db.Orders
            .Include(o => o.Items)
            .Include(o => o.Notes)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null) return null;

        return new OrderDetailDto(order.Id, order.OrderNumber, order.Status, order.OrderDate, order.Total,
            order.Items.OrderBy(i => i.Id).Select(i => new OrderItemDto(i.Id, i.ProductName, i.Quantity, i.UnitPrice)).ToList(),
            order.Notes.OrderBy(n => n.Id).Select(n => new OrderNoteDto(n.Id, n.Body, n.CreatedAt)).ToList());
    }

    // Filtering in memory: ToListAsync runs before Where, so every order leaves the database.
    public async Task<List<OrderDto>> SearchAsync(string status, DateTime from)
    {
        var orders = await db.Orders.ToListAsync();

        return orders
            .Where(o => o.Status == status && o.OrderDate >= from)
            .OrderByDescending(o => o.OrderDate)
            .ThenByDescending(o => o.Id)
            .Select(o => new OrderDto(o.Id, o.CustomerId, o.OrderNumber, o.Status, o.OrderDate, o.Total))
            .ToList();
    }

    // N+1: one query for the orders, then one more query per order for its items.
    public async Task<List<OrderSummaryDto>> GetOrderSummariesAsync(int customerId)
    {
        var orders = await db.Orders.Where(o => o.CustomerId == customerId).OrderBy(o => o.Id).ToListAsync();

        var summaries = new List<OrderSummaryDto>();
        foreach (var order in orders)
        {
            var items = await db.OrderItems.Where(i => i.OrderId == order.Id).ToListAsync();
            summaries.Add(new OrderSummaryDto(order.Id, order.OrderNumber, order.OrderDate,
                items.Count, items.Sum(i => i.Quantity * i.UnitPrice)));
        }

        return summaries;
    }
}
