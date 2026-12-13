using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Idempotency.Api;

public sealed record CreateOrder(string Product, int Quantity);

public sealed record OrderResponse(Guid Id, string Product, int Quantity);

/// <summary>Stands in for a slow downstream call. "flaky-widget" fails the first time it is reserved.</summary>
public sealed class InventoryService(TimeSpan delay)
{
    private readonly ConcurrentDictionary<string, int> _calls = new();

    public async Task ReserveAsync(string product, CancellationToken cancellationToken)
    {
        await Task.Delay(delay, cancellationToken);
        if (product == "flaky-widget" && _calls.AddOrUpdate(product, 1, (_, n) => n + 1) == 1)
        {
            throw new InvalidOperationException("Inventory service unavailable");
        }
    }
}

public static class OrdersApp
{
    public static WebApplication Build(string databasePath, TimeSpan inventoryDelay)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        builder.Services.AddDbContext<OrdersDb>(o => o.UseSqlite($"Data Source={databasePath}"));
        builder.Services.AddSingleton(new InventoryService(inventoryDelay));
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddProblemDetails();

        var app = builder.Build();
        app.UseExceptionHandler();

        using (var scope = app.Services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<OrdersDb>().Database.EnsureCreated();
        }

        app.MapPost("/orders", async Task<Results<Created<OrderResponse>, ValidationProblem>> (
                CreateOrder request, HttpContext http, OrdersDb db, InventoryService inventory) =>
            {
                if (request.Quantity <= 0)
                {
                    return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["quantity"] = ["Quantity must be at least 1."],
                    });
                }

                await inventory.ReserveAsync(request.Product, http.RequestAborted);

                var order = new Order
                {
                    Id = Guid.CreateVersion7(),
                    UserId = http.Request.Headers[IdempotencyFilter<CreateOrder>.UserHeader].ToString(),
                    Product = request.Product,
                    Quantity = request.Quantity,
                    CreatedAt = DateTime.UtcNow,
                };
                db.Orders.Add(order);
                await db.SaveChangesAsync(http.RequestAborted);

                return TypedResults.Created($"/orders/{order.Id}", new OrderResponse(order.Id, order.Product, order.Quantity));
            })
            .AddEndpointFilter<IdempotencyFilter<CreateOrder>>();

        app.MapGet("/orders/count", (OrdersDb db) => db.Orders.CountAsync());

        return app;
    }

    public static Uri BaseAddress(this WebApplication app) =>
        new(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First());
}
