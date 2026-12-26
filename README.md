# Keyset Pagination in EF Core: Fast Deep Pages with a Cursor

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[Keyset Pagination in EF Core: Fast Deep Pages with a Cursor](https://dotnetacademy.dev/lesson/keyset-pagination-in-ef-core-fast-deep-pages-with-a-cursor/512).

```csharp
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
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- `Microsoft.EntityFrameworkCore.Sqlite` 11.0.1
- No server or Docker: the feed is a temporary SQLite file with 200,000 posts, rebuilt on every run

## Projects

| Project | What it shows |
| --- | --- |
| `KeysetPaging` | A 200,000-post feed indexed on `(CreatedAt, Id)`. It prints the SQL of `Skip`/`Take` and keyset paging, the median time of pages 1 to 9,000 with both, and how many posts a client sees when it walks the whole feed with and without the `Id` tie-breaker |

## Run

```bash
dotnet run --project KeysetPaging
```
