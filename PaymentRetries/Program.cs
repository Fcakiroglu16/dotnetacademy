using Microsoft.EntityFrameworkCore;
using PaymentRetries;

var dbPath = Path.Combine(Path.GetTempPath(), "payment-retries.db");
File.Delete(dbPath);
var lostAck = new LostCommitAckInterceptor();

await using (var setup = new PaymentsDb(dbPath, lostAck))
{
    await setup.Database.EnsureCreatedAsync();
}

// 1. Plain SaveChanges on a retrying strategy, no request id.
Console.WriteLine("1) SaveChangesAsync, no request id");
lostAck.FailNextCommit();
await using (var db = new PaymentsDb(dbPath, lostAck))
{
    db.LegacyCharges.Add(new LegacyCharge { Amount = 49.90m });
    await db.SaveChangesAsync();
    Console.WriteLine($"   rows for one payment: {await db.LegacyCharges.CountAsync()}");
}

// 2. Same retry, but the request id has a unique index.
Console.WriteLine("2) SaveChangesAsync, unique request id");
var requestId = Guid.CreateVersion7();
lostAck.FailNextCommit();
await using (var db = new PaymentsDb(dbPath, lostAck))
{
    db.Charges.Add(new Charge { RequestId = requestId, Amount = 49.90m });
    try
    {
        await db.SaveChangesAsync();
    }
    catch (DbUpdateException ex)
    {
        Console.WriteLine($"   caller gets an error: {ex.InnerException?.Message}");
    }

    Console.WriteLine($"   rows for one payment: {await db.Charges.CountAsync(c => c.RequestId == requestId)}");
}

// 3. ExecuteInTransactionAsync asks the database whether the commit landed.
Console.WriteLine("3) ExecuteInTransactionAsync with verifySucceeded");
requestId = Guid.CreateVersion7();
lostAck.FailNextCommit();
await using (var db = new PaymentsDb(dbPath, lostAck))
{
    db.Charges.Add(new Charge { RequestId = requestId, Amount = 49.90m });

    var strategy = db.Database.CreateExecutionStrategy();
    await strategy.ExecuteInTransactionAsync(
        db,
        operation: (context, ct) => context.SaveChangesAsync(acceptAllChangesOnSuccess: false, ct),
        verifySucceeded: async (context, ct) =>
        {
            var landed = await context.Charges.AsNoTracking()
                .AnyAsync(c => c.RequestId == requestId, ct);
            Console.WriteLine($"   verifySucceeded: row is there = {landed}");
            return landed;
        });
    db.ChangeTracker.AcceptAllChanges();

    Console.WriteLine($"   rows for one payment: {await db.Charges.CountAsync(c => c.RequestId == requestId)}");
}
