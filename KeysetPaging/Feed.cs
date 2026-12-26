using Microsoft.EntityFrameworkCore;

namespace KeysetPaging;

public class Post
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Title { get; set; } = "";
}

// The last row the client saw. An API would hand it out as an opaque string.
public record PageCursor(DateTime CreatedAt, int Id);

public class FeedDb(string path) : DbContext
{
    public DbSet<Post> Posts => Set<Post>();

    protected override void OnConfiguring(DbContextOptionsBuilder options) =>
        options.UseSqlite($"Data Source={path}");

    // The index matches the sort order, so a keyset query is one index seek.
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<Post>().HasIndex(p => new { p.CreatedAt, p.Id });
}

public static class FeedQueries
{
    // OFFSET paging: the database walks past every row of the earlier pages.
    public static IQueryable<Post> PageByOffset(this IQueryable<Post> posts, int page, int size) =>
        posts.OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Skip((page - 1) * size)
            .Take(size);

    // Keyset paging: start right after the last row the client saw.
    public static IQueryable<Post> PageAfter(this IQueryable<Post> posts, PageCursor? after, int size)
    {
        if (after is not null)
        {
            posts = posts.Where(p => p.CreatedAt < after.CreatedAt
                || (p.CreatedAt == after.CreatedAt && p.Id < after.Id));
        }

        return posts.OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Take(size);
    }

    // Broken on purpose: without the Id tie-breaker, rows that share a timestamp get skipped.
    public static IQueryable<Post> PageAfterTimestampOnly(this IQueryable<Post> posts, PageCursor? after, int size)
    {
        if (after is not null)
        {
            posts = posts.Where(p => p.CreatedAt < after.CreatedAt);
        }

        return posts.OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Take(size);
    }

    public static PageCursor? NextCursor(this List<Post> page, int size) =>
        page.Count < size ? null : new PageCursor(page[^1].CreatedAt, page[^1].Id);
}
