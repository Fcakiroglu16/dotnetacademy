using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StockOrders;

namespace StockOrders.Tests;

public sealed class SaveTests : IAsyncLifetime
{
    private static readonly LineRequest[] Fits = [new(ShopDatabase.Lamp, 2), new(ShopDatabase.Shade, 1)];
    private static readonly LineRequest[] TooManyShades = [new(ShopDatabase.Lamp, 2), new(ShopDatabase.Shade, 2)];
    private static readonly LineRequest[] OneLamp = [new(ShopDatabase.Lamp, 1)];

    private ShopDatabase _shop = null!;

    public async Task InitializeAsync() => _shop = await ShopDatabase.CreateAsync();

    public Task DisposeAsync()
    {
        _shop.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task One_save_commits_the_order_and_the_stock_together()
    {
        await using var db = _shop.NewContext();

        await OrderService.PlaceWithOneSaveAsync(db, "ORD-1001", Fits);

        Assert.Equal(new ShopState(Lamps: 3, Shades: 0, Orders: 1, Lines: 2), await _shop.StateAsync());
    }

    [Fact]
    public async Task One_save_that_fails_leaves_nothing_behind()
    {
        await using var db = _shop.NewContext();

        var ex = await Assert.ThrowsAsync<DbUpdateException>(
            () => OrderService.PlaceWithOneSaveAsync(db, "ORD-1002", TooManyShades));

        var sqlite = Assert.IsType<SqliteException>(ex.InnerException);
        Assert.Equal(19, sqlite.SqliteErrorCode); // SQLITE_CONSTRAINT
        Assert.Contains("CK_Products_OnHand_NotNegative", sqlite.Message);
        // The valid lamp decrement was rolled back with the rest.
        Assert.Equal(new ShopState(Lamps: 5, Shades: 1, Orders: 0, Lines: 0), await _shop.StateAsync());
    }

    [Fact]
    public async Task Two_saves_leave_an_order_without_its_stock()
    {
        await using var db = _shop.NewContext();

        await Assert.ThrowsAsync<DbUpdateException>(
            () => OrderService.PlaceWithTwoSavesAsync(db, "ORD-1002", TooManyShades));

        Assert.Equal(new ShopState(Lamps: 5, Shades: 1, Orders: 1, Lines: 2), await _shop.StateAsync());
    }

    [Fact]
    public async Task Atomic_saves_still_lose_a_concurrent_update()
    {
        await Races.TrackedRaceAsync(_shop, quantity: 3);

        // Six lamps sold from a shelf of five, and the shelf says two are left.
        var state = await _shop.StateAsync();
        Assert.Equal(2, state.Orders);
        Assert.Equal(2, state.Lamps);
    }

    [Fact]
    public async Task Set_based_decrement_rejects_the_second_order()
    {
        await Assert.ThrowsAsync<OutOfStockException>(() => Races.SetBasedRaceAsync(_shop, quantity: 3));

        Assert.Equal(new ShopState(Lamps: 2, Shades: 1, Orders: 1, Lines: 1), await _shop.StateAsync());
    }

    [Fact]
    public async Task ExecuteUpdate_outside_a_transaction_keeps_its_change_when_the_save_fails()
    {
        await using (var first = _shop.NewContext())
        {
            await OrderService.PlaceAsync(first, "ORD-2001", OneLamp);
        }

        await using var retry = _shop.NewContext();
        await Assert.ThrowsAsync<DbUpdateException>(
            () => OrderService.PlaceSetBasedWithoutTransactionAsync(retry, "ORD-2001", OneLamp));

        // One lamp left the shelf for an order that was never recorded.
        Assert.Equal(new ShopState(Lamps: 3, Shades: 1, Orders: 1, Lines: 1), await _shop.StateAsync());
    }

    [Fact]
    public async Task Explicit_transaction_rolls_back_the_ExecuteUpdate_too()
    {
        await using (var first = _shop.NewContext())
        {
            await OrderService.PlaceAsync(first, "ORD-2001", OneLamp);
        }

        await using var retry = _shop.NewContext();
        await Assert.ThrowsAsync<DbUpdateException>(
            () => OrderService.PlaceAsync(retry, "ORD-2001", OneLamp));

        Assert.Equal(new ShopState(Lamps: 4, Shades: 1, Orders: 1, Lines: 1), await _shop.StateAsync());
    }

    [Fact]
    public async Task Explicit_transaction_rolls_back_when_a_later_line_is_out_of_stock()
    {
        await using var db = _shop.NewContext();

        await Assert.ThrowsAsync<OutOfStockException>(
            () => OrderService.PlaceAsync(db, "ORD-3001", TooManyShades));

        // The lamp UPDATE ran before the shade line failed, and it was undone.
        Assert.Equal(new ShopState(Lamps: 5, Shades: 1, Orders: 0, Lines: 0), await _shop.StateAsync());
    }

    [Fact]
    public async Task SaveChanges_inside_an_open_transaction_does_not_commit_on_its_own()
    {
        await using var db = _shop.NewContext();

        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            db.Orders.Add(OrderService.NewOrder("ORD-4001", OneLamp));
            await db.SaveChangesAsync();
            // No CommitAsync: disposing the transaction rolls it back.
        }

        Assert.Equal(0, (await _shop.StateAsync()).Orders);
    }
}
