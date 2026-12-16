using Microsoft.AspNetCore.Mvc;
using OrderDesk.Services;

namespace OrderDesk.Controllers;

// An ordinary MVC controller. Nothing here knows about Blazor.
public sealed class OrdersController(IOrderService orders) : Controller
{
    public async Task<IActionResult> Details(int id)
    {
        var order = await orders.GetOrderAsync(id);
        return order is null ? NotFound() : View(order);
    }
}
