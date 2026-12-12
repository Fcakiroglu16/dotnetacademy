Invoice[] invoices = [new("INV-101", 100m), new("INV-102", 70m), new("INV-103", 60m)];
Payment[] payments = [new("INV-101", 35m), new("INV-101", 65m),
    new("INV-103", 50m), new("INV-999", 12m)];

Settlement[] totals = payments.GroupBy(payment => payment.Id, StringComparer.Ordinal)
    .Select(group => new Settlement(group.Key, group.Sum(payment => payment.Amount)))
    .ToArray();

string[] report = invoices.FullJoin(totals, invoice => invoice.Id, total => total.Id)
    .OrderBy(pair => pair.Item1?.Id ?? pair.Item2!.Id, StringComparer.Ordinal)
    .Select(pair => Reconcile(pair.Item1, pair.Item2))
    .ToArray();

if (!report.SequenceEqual(["INV-101 settled", "INV-102 missing payment",
        "INV-103 short by 10.00", "INV-999 unmatched payment"]))
    throw new InvalidOperationException("Incorrect settlement report.");

foreach (string row in report)
    Console.WriteLine(row);

static string Reconcile(Invoice? invoice, Settlement? settlement) => (invoice, settlement) switch
{
    (null, { } unmatched) => $"{unmatched.Id} unmatched payment",
    ({ } unpaid, null) => $"{unpaid.Id} missing payment",
    ({ } issued, { } paid) when issued.Amount == paid.Amount => $"{issued.Id} settled",
    ({ } issued, { } paid) when issued.Amount > paid.Amount =>
        FormattableString.Invariant($"{issued.Id} short by {issued.Amount - paid.Amount:0.00}"),
    ({ } issued, { } paid) =>
        FormattableString.Invariant($"{issued.Id} overpaid by {paid.Amount - issued.Amount:0.00}"),
    _ => throw new InvalidOperationException("A reconciliation row needs at least one source.")
};

public sealed record Invoice(string Id, decimal Amount);
public sealed record Payment(string Id, decimal Amount);
public sealed record Settlement(string Id, decimal Amount);
