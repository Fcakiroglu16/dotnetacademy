using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ToolLoans;

public enum LendResult { Lent, AlreadyOut }

public static class Lending
{
    public static async Task<LendResult> LendAsync(
        LendingDb db, int toolId, string borrower, Barrier? everyoneHasChecked = null)
    {
        // The fast path: most of the time the tool has been out for days.
        if (await db.Loans.AnyAsync(l => l.ToolId == toolId && l.ReturnedOn == null))
            return LendResult.AlreadyOut;

        // Demo only: hold every request here until all of them have checked.
        everyoneHasChecked?.SignalAndWait();

        db.Loans.Add(new Loan { ToolId = toolId, Borrower = borrower });
        try
        {
            await db.SaveChangesAsync();
            return LendResult.Lent;
        }
        catch (DbUpdateException ex) when (IsOneOpenLoanViolation(ex))
        {
            // The database refused the second open loan: same answer as the check.
            return LendResult.AlreadyOut;
        }
    }

    // SQLITE_CONSTRAINT_UNIQUE is extended error code 2067.
    static bool IsOneOpenLoanViolation(DbUpdateException ex) =>
        ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 } sqlite
        && sqlite.Message.Contains("Loans.ToolId");
}
