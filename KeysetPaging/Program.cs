using System.Diagnostics;
using System.Globalization;
using KeysetPaging;
using Microsoft.EntityFrameworkCore;

const int TotalPosts = 200_000;
const int PageSize = 20;
CultureInfo.CurrentCulture = CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

var path = Path.Combine(Path.GetTempPath(), "keyset-paging.db");
await SeedAsync(path);

await using var db = new FeedDb(path);
var posts = db.Posts.AsNoTracking();
Console.WriteLine($"{TotalPosts:N0} posts, {PageSize} per page, newest first\n");

// 1. The SQL of each approach for a deep page.
var deepCursor = await CursorBeforePageAsync(9_000);
Console.WriteLine("Skip/Take SQL:");
Console.WriteLine(posts.PageByOffset(9_000, PageSize).ToQueryString() + "\n");
Console.WriteLine("Keyset SQL:");
Console.WriteLine(posts.PageAfter(deepCursor, PageSize).ToQueryString() + "\n");

// 2. Median time per page, shallow to deep.
Console.WriteLine("Page    Skip/Take    Keyset");
foreach (var page in new[] { 1, 100, 1_000, 5_000, 9_000 })
{
    var cursor = await CursorBeforePageAsync(page);
    var offset = await MedianMsAsync(() => posts.PageByOffset(page, PageSize).ToListAsync());
    var keyset = await MedianMsAsync(() => posts.PageAfter(cursor, PageSize).ToListAsync());
    Console.WriteLine($"{page,5}  {offset,8:F2} ms  {keyset,6:F2} ms");
}

// 3. Walk the whole feed with both cursor rules and count what the client sees.
Console.WriteLine();
Console.WriteLine($"Walk with CreatedAt + Id: {await WalkAsync(useTieBreaker: true):N0} posts seen");
Console.WriteLine($"Walk with CreatedAt only: {await WalkAsync(useTieBreaker: false):N0} posts seen");

async Task<PageCursor?> CursorBeforePageAsync(int page)
{
    if (page == 1)
    {
        return null;
    }

    var last = await posts.PageByOffset(page - 1, PageSize).ToListAsync();
    return last.NextCursor(PageSize);
}

async Task<int> WalkAsync(bool useTieBreaker)
{
    var seen = new HashSet<int>();
    PageCursor? cursor = null;
    do
    {
        var page = useTieBreaker
            ? await posts.PageAfter(cursor, PageSize).ToListAsync()
            : await posts.PageAfterTimestampOnly(cursor, PageSize).ToListAsync();
        seen.UnionWith(page.Select(p => p.Id));
        cursor = page.NextCursor(PageSize);
    }
    while (cursor is not null);

    return seen.Count;
}

static async Task<double> MedianMsAsync(Func<Task<List<Post>>> query)
{
    await query(); // warm up
    var times = new List<double>();
    for (var i = 0; i < 25; i++)
    {
        var start = Stopwatch.GetTimestamp();
        await query();
        times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
    }

    times.Sort();
    return times[times.Count / 2];
}

static async Task SeedAsync(string path)
{
    await using var db = new FeedDb(path);
    await db.Database.EnsureDeletedAsync();
    await db.Database.EnsureCreatedAsync();

    // Three posts per minute, so many posts share the same CreatedAt value.
    var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    db.ChangeTracker.AutoDetectChangesEnabled = false;
    db.Posts.AddRange(Enumerable.Range(0, TotalPosts).Select(i => new Post
    {
        CreatedAt = start.AddMinutes(i / 3),
        Title = $"Post {i + 1}"
    }));
    await db.SaveChangesAsync();
}
