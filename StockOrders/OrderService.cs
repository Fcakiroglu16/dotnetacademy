using Microsoft.EntityFrameworkCore;

namespace StockOrders;

public sealed record LineRequest(int ProductId, int Quantity);

public sealed class OutOfStockException(int productId)
    : Exception($"Not enough stock for product {productId}.");

public static class OrderService
{
    public static Order NewOrder(string reference, IReadOnlyList<LineRequest> lines)
    {
        var order = new Order { Reference = reference };
        foreach (var line in lines)
        {
            order.Lines.Add(new OrderLine { ProductId = line.ProductId, Quantity = line.Quantity });
        }

        return order;
    }

    // A. Every change in one SaveChangesAsync: EF Core applies them in one transaction.
    public static async Task PlaceWithOneSaveAsync(ShopDb db, string reference, IReadOnlyList<LineRequest> lines)
    {
        var order = NewOrder(reference, lines);
        foreach (var line in lines)
        {
            var product = await db.Products.SingleAsync(p => p.Id == line.ProductId);
            product.OnHand -= line.Quantity;
        }

        db.Orders.Add(order);
        await db.SaveChangesAsync();
    }

    // B. The same changes split over two saves: each save commits on its own.
    public static async Task PlaceWithTwoSavesAsync(ShopDb db, string reference, IReadOnlyList<LineRequest> lines)
    {
        db.Orders.Add(NewOrder(reference, lines));
        await db.SaveChangesAsync(); // commit 1: the order and its lines

        foreach (var line in lines)
        {
            var product = await db.Products.SingleAsync(p => p.Id == line.ProductId);
            product.OnHand -= line.Quantity;
        }

        await db.SaveChangesAsync(); // commit 2: the stock
    }

    // C. A set-based decrement: the check and the write are one UPDATE statement.
    // ExecuteUpdateAsync runs immediately; it is not part of the next SaveChangesAsync.
    public static async Task TakeStockAsync(ShopDb db, LineRequest line)
    {
        var updated = await db.Products
            .Where(p => p.Id == line.ProductId && p.OnHand >= line.Quantity)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(p => p.OnHand, p => p.OnHand - line.Quantity));

        if (updated == 0)
        {
            throw new OutOfStockException(line.ProductId);
        }
    }

    public static async Task PlaceSetBasedWithoutTransactionAsync(
        ShopDb db, string reference, IReadOnlyList<LineRequest> lines)
    {
        var order = NewOrder(reference, lines);
        foreach (var line in lines)
        {
            await TakeStockAsync(db, line); // committed right away
        }

        db.Orders.Add(order);
        await db.SaveChangesAsync(); // may fail after the stock is already gone
    }

    // D. The smallest explicit transaction that holds both kinds of write together.
    public static async Task PlaceAsync(ShopDb db, string reference, IReadOnlyList<LineRequest> lines)
    {
        var order = NewOrder(reference, lines);

        await using var transaction = await db.Database.BeginTransactionAsync();
        foreach (var line in lines)
        {
            await TakeStockAsync(db, line);
        }

        db.Orders.Add(order);
        await db.SaveChangesAsync(); // joins the open transaction and does not commit
        await transaction.CommitAsync();
        // Any exception above skips CommitAsync; disposing the transaction rolls it back.
    }
}
