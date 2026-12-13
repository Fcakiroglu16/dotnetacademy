using Marten;

namespace MartenUnions;

/// <summary>
/// LINQ over a union member. Every query goes through <c>Payment.Value</c>:
/// a union pattern such as <c>x.Payment is Card</c> does not compile inside an expression tree.
/// </summary>
public static class InvoiceQueries
{
    // Which case does the union hold?
    public static Task<IReadOnlyList<Invoice>> PaidByCard(IQuerySession session) =>
        session.Query<Invoice>().Where(x => x.Payment.Value is Card).OrderBy(x => x.Name).ToListAsync();

    // A member of one case: cast to the case first. Rows holding Cash never match.
    public static Task<IReadOnlyList<Invoice>> CardEndingWith(IQuerySession session, string last4) =>
        session.Query<Invoice>().Where(x => ((Card)x.Payment.Value!).Last4 == last4).ToListAsync();

    // Even "!=" only matches rows that hold a Card: on a Cash row Last4 reads as null.
    public static Task<IReadOnlyList<Invoice>> CardNotEndingWith(IQuerySession session, string last4) =>
        session.Query<Invoice>().Where(x => ((Card)x.Payment.Value!).Last4 != last4).ToListAsync();

    public static Task<IReadOnlyList<Invoice>> CashOver(IQuerySession session, decimal amount) =>
        session.Query<Invoice>().Where(x => (x.Payment.Value as Cash)!.Amount > amount).ToListAsync();

    // The default union holds no case at all.
    public static Task<IReadOnlyList<Invoice>> Unpaid(IQuerySession session) =>
        session.Query<Invoice>().Where(x => x.Payment.Value == null).ToListAsync();

    // Order by, and project, a member of a case.
    public static Task<IReadOnlyList<string>> CashInvoicesByAmount(IQuerySession session) =>
        session.Query<Invoice>()
            .Where(x => x.Payment.Value is Cash)
            .OrderByDescending(x => ((Cash)x.Payment.Value!).Amount)
            .Select(x => x.Name)
            .ToListAsync();

    // Marten refuses to group by the union itself instead of guessing.
    public static Task<IReadOnlyList<int>> CountPerPayment(IQuerySession session) =>
        session.Query<Invoice>().GroupBy(x => x.Payment).Select(g => g.Count()).ToListAsync();
}
