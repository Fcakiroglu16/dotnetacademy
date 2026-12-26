using AuctionBids;
using Microsoft.EntityFrameworkCore;

var folder = Directory.CreateTempSubdirectory("auction-bids").FullName;

// 1. Read, check, save: no token, so the late writer wins.
Console.WriteLine("1) No concurrency token");
var plainPath = Path.Combine(folder, "plain.db");
await SeedAsync(new AuctionDb(plainPath));

await using (var alice = new AuctionDb(plainPath))
await using (var bob = new AuctionDb(plainPath, showSql: true))
{
    var aliceLot = await alice.Lots.SingleAsync();
    var bobLot = await bob.Lots.SingleAsync(); // both read 100

    TryBid(aliceLot, "Alice", 120);
    await alice.SaveChangesAsync();

    TryBid(bobLot, "Bob", 110); // checked against the stale 100
    await bob.SaveChangesAsync();
}
await PrintLotAsync(new AuctionDb(plainPath));

// 2. Same race with a concurrency token: Bob's save is refused.
Console.WriteLine("2) Version as a concurrency token");
var guardedPath = Path.Combine(folder, "guarded.db");
await SeedAsync(new GuardedAuctionDb(guardedPath));

await using (var alice = new GuardedAuctionDb(guardedPath))
await using (var bob = new GuardedAuctionDb(guardedPath, showSql: true))
{
    var aliceLot = await alice.Lots.SingleAsync();
    var bobLot = await bob.Lots.SingleAsync();

    TryBid(aliceLot, "Alice", 120);
    await alice.SaveChangesAsync();

    TryBid(bobLot, "Bob", 110);
    try
    {
        await bob.SaveChangesAsync();
    }
    catch (DbUpdateConcurrencyException)
    {
        Console.WriteLine("   Bob: DbUpdateConcurrencyException, the row changed after he read it");

        // Re-read with a fresh context and run the business rule again.
        await using var fresh = new GuardedAuctionDb(guardedPath);
        var current = await fresh.Lots.SingleAsync();
        if (!TryBid(current, "Bob", 110))
        {
            Console.WriteLine($"   Bob: 409 Conflict, current price is {current.CurrentPrice}");
        }
    }
}
await PrintLotAsync(new GuardedAuctionDb(guardedPath));

// 3. Compare-and-swap in one statement: 20 bids at the same time.
Console.WriteLine("3) ExecuteUpdateAsync compare-and-swap, 20 parallel bids");
var casPath = Path.Combine(folder, "cas.db");
await SeedAsync(new AuctionDb(casPath));

await BidInOneStatementAsync(casPath, "Probe", 101, showSql: true);
var bids = Enumerable.Range(102, 20).OrderBy(_ => Random.Shared.Next()).ToArray();
var results = await Task.WhenAll(bids.Select(amount =>
    BidInOneStatementAsync(casPath, $"Bidder{amount}", amount)));

Console.WriteLine($"   accepted: {results.Count(rows => rows == 1)}, rejected: {results.Count(rows => rows == 0)}");
await PrintLotAsync(new AuctionDb(casPath));

static bool TryBid(Lot lot, string bidder, int amount)
{
    if (amount <= lot.CurrentPrice)
    {
        return false;
    }

    lot.CurrentPrice = amount;
    lot.LeadingBidder = bidder;
    lot.Version = Guid.NewGuid(); // new token value on every write
    return true;
}

static async Task<int> BidInOneStatementAsync(string path, string bidder, int amount, bool showSql = false)
{
    await using var db = new AuctionDb(path, showSql);

    // The rule lives in WHERE: the row changes only if the bid is still higher.
    return await db.Lots
        .Where(l => l.Id == 1 && l.CurrentPrice < amount)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(l => l.CurrentPrice, amount)
            .SetProperty(l => l.LeadingBidder, bidder)
            .SetProperty(l => l.Version, Guid.NewGuid()));
}

static async Task SeedAsync(AuctionDb db)
{
    await using (db)
    {
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();
        db.Lots.Add(new Lot { Id = 1, Title = "Vintage camera", CurrentPrice = 100, Version = Guid.NewGuid() });
        await db.SaveChangesAsync();
    }
}

static async Task PrintLotAsync(AuctionDb db)
{
    await using (db)
    {
        var lot = await db.Lots.AsNoTracking().SingleAsync();
        Console.WriteLine($"   Result: {lot.Title} at {lot.CurrentPrice}, leading bidder {lot.LeadingBidder}");
        Console.WriteLine();
    }
}
