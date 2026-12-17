using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StockOrders;

LineRequest[] fits = [new(ShopDatabase.Lamp, 2), new(ShopDatabase.Shade, 1)];
LineRequest[] tooManyShades = [new(ShopDatabase.Lamp, 2), new(ShopDatabase.Shade, 2)];
LineRequest[] oneLamp = [new(ShopDatabase.Lamp, 1)];

Console.WriteLine("Start of every scenario: lamps=5, shades=1, orders=0, lines=0");
Console.WriteLine();

await Scenario("1. One SaveChangesAsync, order fits", async shop =>
{
    await using var db = shop.NewContext();
    await OrderService.PlaceWithOneSaveAsync(db, "ORD-1001", fits);
});

await Scenario("2. One SaveChangesAsync, shade line breaks the CHECK", async shop =>
{
    await using var db = shop.NewContext();
    await OrderService.PlaceWithOneSaveAsync(db, "ORD-1002", tooManyShades);
});

await Scenario("3. Two saves, shade line breaks the CHECK", async shop =>
{
    await using var db = shop.NewContext();
    await OrderService.PlaceWithTwoSavesAsync(db, "ORD-1002", tooManyShades);
});

await Scenario("4. Two clerks, tracked read-modify-write, 3 lamps each", async shop =>
{
    await Races.TrackedRaceAsync(shop, quantity: 3);
});

await Scenario("5. Same two orders, set-based decrement in a transaction", async shop =>
{
    await Races.SetBasedRaceAsync(shop, quantity: 3);
});

await Scenario("6. Set-based decrement, repeated reference, no transaction", async shop =>
{
    await using (var first = shop.NewContext())
    {
        await OrderService.PlaceAsync(first, "ORD-2001", oneLamp);
    }

    await using var retry = shop.NewContext();
    await OrderService.PlaceSetBasedWithoutTransactionAsync(retry, "ORD-2001", oneLamp);
});

await Scenario("7. Set-based decrement, repeated reference, explicit transaction", async shop =>
{
    await using (var first = shop.NewContext())
    {
        await OrderService.PlaceAsync(first, "ORD-2001", oneLamp);
    }

    await using var retry = shop.NewContext();
    await OrderService.PlaceAsync(retry, "ORD-2001", oneLamp);
});

static async Task Scenario(string title, Func<ShopDatabase, Task> run)
{
    using var shop = await ShopDatabase.CreateAsync();
    string outcome;
    try
    {
        await run(shop);
        outcome = "succeeded";
    }
    catch (DbUpdateException ex) when (ex.InnerException is SqliteException sqlite)
    {
        outcome = $"DbUpdateException, SQLite error {sqlite.SqliteErrorCode}: {sqlite.Message.Split('\'')[1]}";
    }
    catch (OutOfStockException ex)
    {
        outcome = $"OutOfStockException: {ex.Message}";
    }

    Console.WriteLine(title);
    Console.WriteLine($"   outcome: {outcome}");
    Console.WriteLine($"   state:   {await shop.StateAsync()}");
    Console.WriteLine();
}
