using Microsoft.EntityFrameworkCore;

namespace ShopQueries;

// The same three queries, rewritten so the database does the work.
public class FastOrderQueries(ShopContext db)
{
    // Project only the columns the response needs and load each collection with its own query.
    public Task<OrderDetailDto?> GetOrderDetailAsync(int id) =>
        db.Orders
            .Where(o => o.Id == id)
            .AsSplitQuery()
            .Select(o => new OrderDetailDto(o.Id, o.OrderNumber, o.Status, o.OrderDate, o.Total,
                o.Items.OrderBy(i => i.Id).Select(i => new OrderItemDto(i.Id, i.ProductName, i.Quantity, i.UnitPrice)).ToList(),
                o.Notes.OrderBy(n => n.Id).Select(n => new OrderNoteDto(n.Id, n.Body, n.CreatedAt)).ToList()))
            .FirstOrDefaultAsync();

    // Where and OrderBy stay on IQueryable, so they become WHERE and ORDER BY in SQL.
    public Task<List<OrderDto>> SearchAsync(string status, DateTime from) =>
        db.Orders
            .Where(o => o.Status == status && o.OrderDate >= from)
            .OrderByDescending(o => o.OrderDate)
            .ThenByDescending(o => o.Id)
            .Select(o => new OrderDto(o.Id, o.CustomerId, o.OrderNumber, o.Status, o.OrderDate, o.Total))
            .ToListAsync();

    // Count and Sum over the navigation become correlated subqueries: one round trip, one row per order.
    public Task<List<OrderSummaryDto>> GetOrderSummariesAsync(int customerId) =>
        db.Orders
            .Where(o => o.CustomerId == customerId)
            .OrderBy(o => o.Id)
            .Select(o => new OrderSummaryDto(o.Id, o.OrderNumber, o.OrderDate,
                o.Items.Count(),
                o.Items.Sum(i => i.Quantity * i.UnitPrice)))
            .ToListAsync();
}
