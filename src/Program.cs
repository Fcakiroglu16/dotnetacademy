PriceBook book = new(new Dictionary<string, decimal> { ["TR"] = 250m });
decimal? price = book["TR"];

if (price != 250m || book["US"] is not null)
    throw new InvalidOperationException("Unexpected price lookup.");

Console.WriteLine($"TR: {price}");

public sealed record PriceBook(IReadOnlyDictionary<string, decimal> Prices);

public static class PriceBookExtensions
{
    extension(PriceBook book)
    {
        public decimal? this[string countryCode] =>
            book.Prices.TryGetValue(countryCode, out decimal price) ? price : null;
    }
}
