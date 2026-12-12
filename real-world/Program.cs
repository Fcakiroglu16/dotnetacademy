InventorySnapshot inventory = new(new Dictionary<(string Warehouse, string Sku), int>
{
    [("IST", "CH-01")] = 3,
    [("ANK", "CH-01")] = 0
});

string[] decisions =
[
    Decide("IST", "CH-01", 2),
    Decide("ANK", "CH-01", 2),
    Decide("ANK", "CH-02", 2)
];
if (!decisions.SequenceEqual(["IST / CH-01: pick 2", "ANK / CH-01: replenish",
        "ANK / CH-02: stock untracked"]))
    throw new InvalidOperationException("Unexpected warehouse routing.");

foreach (string decision in decisions)
    Console.WriteLine(decision);

string Decide(string warehouse, string sku, int required)
{
    int? quantity = inventory[warehouse, sku];
    string action = quantity switch
    {
        null => "stock untracked",
        int available when available >= required => $"pick {required}",
        _ => "replenish"
    };
    return $"{warehouse} / {sku}: {action}";
}

public sealed record InventorySnapshot(
    IReadOnlyDictionary<(string Warehouse, string Sku), int> Quantities);

public static class InventoryExtensions
{
    extension(InventorySnapshot inventory)
    {
        public int? this[string warehouse, string sku] =>
            inventory.Quantities.TryGetValue((warehouse, sku), out int quantity)
                ? quantity : null;
    }
}
