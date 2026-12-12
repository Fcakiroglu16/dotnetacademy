Invoice[] invoices = [new(101), new(102)];
Payment[] payments = [new(102), new(103)];

string[] report = invoices.FullJoin(payments, invoice => invoice.Id, payment => payment.Id)
    .Select(pair => $"{pair.Item1?.Id.ToString() ?? "-"} / {pair.Item2?.Id.ToString() ?? "-"}")
    .OrderBy(row => row, StringComparer.Ordinal)
    .ToArray();

if (!report.SequenceEqual(["- / 103", "101 / -", "102 / 102"]))
    throw new InvalidOperationException("Unexpected reconciliation report.");

Console.WriteLine(string.Join(Environment.NewLine, report));

public sealed record Invoice(int Id);
public sealed record Payment(int Id);
