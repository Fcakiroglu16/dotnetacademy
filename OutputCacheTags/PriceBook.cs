using System.Collections.Concurrent;

namespace OutputCacheTags;

public sealed record Quote(string Sku, decimal Price);

// Stands in for the database. Reads counts how often the GET handler really ran.
public sealed class PriceBook
{
    private readonly ConcurrentDictionary<string, decimal> _prices = new() { ["A"] = 9.99m, ["B"] = 24.50m };
    private int _reads;

    public int Reads => _reads;

    public Quote Read(string sku)
    {
        Interlocked.Increment(ref _reads);
        return new Quote(sku, _prices[sku]);
    }

    public void Set(string sku, decimal price) => _prices[sku] = price;
}
