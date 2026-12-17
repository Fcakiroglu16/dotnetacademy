using Microsoft.EntityFrameworkCore;

namespace StockOrders;

public static class Races
{
    // Two clerks load the same lamp row, then each saves an order.
    // Each SaveChangesAsync is atomic, but the second one writes a stock value
    // computed from a read that is already out of date.
    public static async Task TrackedRaceAsync(ShopDatabase shop, int quantity)
    {
        await using var first = shop.NewContext();
        await using var second = shop.NewContext();

        var firstLamp = await first.Products.SingleAsync(p => p.Id == ShopDatabase.Lamp);
        var secondLamp = await second.Products.SingleAsync(p => p.Id == ShopDatabase.Lamp);

        firstLamp.OnHand -= quantity;
        first.Orders.Add(OrderService.NewOrder("RACE-A", [new(ShopDatabase.Lamp, quantity)]));
        await first.SaveChangesAsync();

        secondLamp.OnHand -= quantity;
        second.Orders.Add(OrderService.NewOrder("RACE-B", [new(ShopDatabase.Lamp, quantity)]));
        await second.SaveChangesAsync();
    }

    // The same two orders with the set-based decrement inside a transaction.
    public static async Task SetBasedRaceAsync(ShopDatabase shop, int quantity)
    {
        await using var first = shop.NewContext();
        await using var second = shop.NewContext();

        await OrderService.PlaceAsync(first, "RACE-A", [new(ShopDatabase.Lamp, quantity)]);
        await OrderService.PlaceAsync(second, "RACE-B", [new(ShopDatabase.Lamp, quantity)]);
    }
}
