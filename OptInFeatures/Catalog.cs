using HotChocolate.Types;

namespace OptInFeatures;

public enum BookFormat
{
    Paperback,
    Ebook,

    [RequiresOptIn("audiobooks")]
    Audiobook,
}

public sealed class Book
{
    public required string Isbn { get; init; }
    public required string Title { get; init; }
    public BookFormat Format { get; init; }

    // Works today, but its shape may still change.
    [RequiresOptIn("aiSummaries")]
    public string? AiSummary { get; init; }
}

public sealed class Query
{
    private static readonly Book[] Books =
    [
        new() { Isbn = "978-1", Title = "Native AOT in Practice", Format = BookFormat.Ebook,
                AiSummary = "Trimming, source generators and startup numbers." },
        new() { Isbn = "978-2", Title = "Async All the Way", Format = BookFormat.Audiobook,
                AiSummary = "Tasks, cancellation and runtime async." },
    ];

    public IEnumerable<Book> GetBooks() => Books;
}
