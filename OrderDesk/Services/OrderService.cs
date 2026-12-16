using System.Collections.Concurrent;
using OrderDesk.Models;

namespace OrderDesk.Services;

public interface IOrderService
{
    Task<OrderDetailsViewModel?> GetOrderAsync(int orderId);
    Task<List<OrderLineDto>> GetLinesAsync(int orderId);
    Task UpdateQuantityAsync(int orderId, int lineId, int quantity);
    Task RemoveLineAsync(int orderId, int lineId);
}

// The same service serves the MVC controller and the Razor component.
// In a real app this wraps a DbContext created per operation (IDbContextFactory).
public sealed class InMemoryOrderService(ILogger<InMemoryOrderService> logger) : IOrderService
{
    private readonly ConcurrentDictionary<int, List<OrderLineDto>> lines = new()
    {
        [42] =
        [
            new() { LineId = 1, Description = "Mechanical keyboard", Quantity = 1, UnitPrice = 89.90m },
            new() { LineId = 2, Description = "USB-C cable", Quantity = 3, UnitPrice = 7.50m },
            new() { LineId = 3, Description = "Monitor arm", Quantity = 2, UnitPrice = 45.00m },
        ],
    };

    private int lineLoads;

    // How many times the order lines were read. The tests use it to spot double loads.
    public int LineLoads => Volatile.Read(ref lineLoads);

    public Task<OrderDetailsViewModel?> GetOrderAsync(int orderId) =>
        Task.FromResult(lines.ContainsKey(orderId)
            ? new OrderDetailsViewModel(orderId, $"SO-{orderId:D5}", "Contoso Ltd.", "Deliver to the back entrance.")
            : null);

    public Task<List<OrderLineDto>> GetLinesAsync(int orderId)
    {
        int load = Interlocked.Increment(ref lineLoads);
        logger.LogInformation("Loaded order lines for order {OrderId} (load #{Load})", orderId, load);
        lock (lines)
        {
            // Return copies, like a database query would.
            return Task.FromResult(lines.GetValueOrDefault(orderId, [])
                .Select(l => new OrderLineDto { LineId = l.LineId, Description = l.Description, Quantity = l.Quantity, UnitPrice = l.UnitPrice })
                .ToList());
        }
    }

    public Task UpdateQuantityAsync(int orderId, int lineId, int quantity)
    {
        lock (lines)
        {
            var line = lines.GetValueOrDefault(orderId, []).FirstOrDefault(l => l.LineId == lineId);
            if (line is not null)
            {
                line.Quantity = quantity;
            }
        }
        return Task.CompletedTask;
    }

    public Task RemoveLineAsync(int orderId, int lineId)
    {
        lock (lines)
        {
            lines.GetValueOrDefault(orderId, []).RemoveAll(l => l.LineId == lineId);
        }
        return Task.CompletedTask;
    }
}
