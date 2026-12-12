public static class PickList
{
    public static string[] ForOrder(string id, IEnumerable<OrderLine> lines) =>
        lines.Where(line => line.OrderId == id && !line.Canceled)
            .OrderBy(line => line.Bin, StringComparer.Ordinal)
            .ThenBy(line => line.Sku, StringComparer.Ordinal)
            .Select(line => $"Bin {line.Bin}: {line.Quantity} × {line.Sku}")
            .ToArray();
}

public sealed record OrderLine(string OrderId, string Sku, string Bin, int Quantity, bool Canceled);
