using System.Globalization;

if (args is not [string dateText] ||
    !DateOnly.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture,
        DateTimeStyles.None, out DateOnly reportDate))
{
    Console.Error.WriteLine("Pass the report date as yyyy-MM-dd.");
    return 2;
}

string? mode = Environment.GetEnvironmentVariable("REPORT_MODE");
string? warehouse = Environment.GetEnvironmentVariable("REPORT_WAREHOUSE");
if (mode is not ("summary" or "detail") || string.IsNullOrWhiteSpace(warehouse))
{
    Console.Error.WriteLine("Set REPORT_MODE to summary or detail and provide REPORT_WAREHOUSE.");
    return 2;
}

Order[] orders =
[
    new("ORD-11", "IST", new(2026, 12, 12), 2),
    new("ORD-19", "IST", new(2026, 12, 12), 3),
    new("ORD-29", "ANK", new(2026, 12, 12), 7),
    new("ORD-90", "IST", new(2026, 12, 11), 11)
];

Order[] selected = orders.Where(order => order.Warehouse == warehouse && order.Date == reportDate)
    .OrderBy(order => order.Id, StringComparer.Ordinal).ToArray();

if (mode == "summary")
{
    Console.WriteLine(FormattableString.Invariant(
        $"{reportDate:yyyy-MM-dd} {warehouse}: {selected.Length} orders, {selected.Sum(order => order.Units)} units"));
}
else
{
    foreach (Order order in selected)
        Console.WriteLine($"{order.Id}: {order.Units} units");
}

return 0;

public sealed record Order(string Id, string Warehouse, DateOnly Date, int Units);
