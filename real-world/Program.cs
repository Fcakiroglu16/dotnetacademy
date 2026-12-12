Order[] feed =
[
    new("PO-101", [new Amount(10), new Amount(-2)]),
    new("PO-102", [new Amount(20), new Amount(25)]),
    new("PO-103", [new Amount(8), new EndOfFeed()]),
    new("PO-104", [new Amount(30)])
];

var committed = new Dictionary<string, decimal>(StringComparer.Ordinal);
int rejected = 0;

orders: foreach (Order order in feed)
{
    decimal total = 0;
    foreach (FeedLine line in order.Lines)
    {
        if (line is EndOfFeed)
            break orders;
        if (line is not Amount { Value: > 0 } amount)
        {
            rejected++;
            continue orders;
        }

        total += amount.Value;
    }

    committed.Add(order.Id, total);
}

if (rejected != 1 || committed.Count != 1 ||
    !committed.TryGetValue("PO-102", out decimal amountPaid) || amountPaid != 45m)
    throw new InvalidOperationException("The import committed a partial or incorrect order.");

Console.WriteLine(FormattableString.Invariant($"PO-102 committed for {amountPaid:0.00}"));
Console.WriteLine($"Rejected orders: {rejected}");

public sealed record Order(string Id, FeedLine[] Lines);
public abstract record FeedLine;
public sealed record Amount(decimal Value) : FeedLine;
public sealed record EndOfFeed : FeedLine;
