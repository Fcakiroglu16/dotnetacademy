using System.Text.Json.Serialization;

namespace MartenUnions;

// ---- A union as a document member ----

public record Card(string Last4);

public record Cash(decimal Amount);

// Both cases are JSON objects. System.Text.Json writes a union as its bare case (no wrapper,
// no discriminator), so reading it back needs a classifier that recognises each case by shape.
[JsonUnion(TypeClassifier = typeof(JsonUnionTypeStructuralClassifier))]
public union Payment(Card, Cash);

public class Invoice
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public Payment Payment { get; set; }
}

// ---- A union as an event ----

public record AccountOpened(string Owner);

public record AccountCredited(decimal Amount);

public record AccountDebited(decimal Amount, string Reason);

public union AccountEvent(AccountCredited, AccountDebited);

/// <summary>Self-aggregating stream: one Apply method receives every case of the union.</summary>
public class Account
{
    public Guid Id { get; set; }
    public string Owner { get; set; } = "";
    public decimal Balance { get; set; }
    public int Debits { get; set; }

    public static Account Create(AccountOpened e) => new() { Owner = e.Owner };

    public void Apply(AccountEvent e)
    {
        switch (e)
        {
            case AccountCredited credited:
                Balance += credited.Amount;
                break;
            case AccountDebited debited:
                Balance -= debited.Amount;
                Debits++;
                break;
        }
    }
}
