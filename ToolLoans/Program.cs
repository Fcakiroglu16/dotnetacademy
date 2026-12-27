using Microsoft.EntityFrameworkCore;
using ToolLoans;

const int Ladder = 1;
const int Requests = 8;

foreach (var guarded in new[] { false, true })
{
    var path = Path.Combine(Path.GetTempPath(), $"toolloans-{guarded}.db");
    LendingDb Open() => guarded ? new GuardedLendingDb(path) : new LendingDb(path);

    await using (var setup = Open())
    {
        await setup.Database.EnsureDeletedAsync();
        await setup.Database.EnsureCreatedAsync();
    }

    // Eight people press "Borrow" at the same moment.
    using var barrier = new Barrier(Requests);
    var results = await Task.WhenAll(Enumerable.Range(1, Requests).Select(i => Task.Run(async () =>
    {
        await using var db = Open();
        return await Lending.LendAsync(db, Ladder, $"person-{i}", barrier);
    })));

    await using var check = Open();
    var openLoans = await check.Loans.CountAsync(l => l.ToolId == Ladder && l.ReturnedOn == null);

    Console.WriteLine(guarded ? "With the filtered unique index:" : "Check-then-write only:");
    Console.WriteLine($"  Lent: {results.Count(r => r == LendResult.Lent)}, " +
                      $"AlreadyOut: {results.Count(r => r == LendResult.AlreadyOut)}");
    Console.WriteLine($"  Open loans for the ladder: {openLoans}");

    if (!guarded) continue;

    // Returned loans leave the index, so the ladder can be borrowed again.
    var loan = await check.Loans.SingleAsync(l => l.ToolId == Ladder && l.ReturnedOn == null);
    loan.ReturnedOn = DateTime.UtcNow;
    await check.SaveChangesAsync();

    await using var later = Open();
    Console.WriteLine($"  After return, next borrower: {await Lending.LendAsync(later, Ladder, "person-9")}");
    Console.WriteLine($"  Total loans in history: {await later.Loans.CountAsync()}");

    Console.WriteLine("Index SQL:");
    Console.WriteLine("  " + check.Database.GenerateCreateScript()
        .Split('\n').First(line => line.Contains("CREATE UNIQUE INDEX")).Trim());
}
