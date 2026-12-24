using System.Diagnostics;

namespace ActivityLinks;

public static class Telemetry
{
    public const string SourceName = "Exports";
    public static readonly ActivitySource Source = new(SourceName);

    // Stands in for an exporter: prints every finished span with its trace id,
    // its parent and the traces it links to (ids shortened to 8 characters).
    public static ActivityListener PrintSpans() => new()
    {
        ShouldListenTo = source => source.Name == SourceName,
        Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
        ActivityStopped = span =>
        {
            var parent = span.ParentSpanId == default ? "-" : Short(span.ParentSpanId.ToHexString());
            var links = string.Join(", ", span.Links.Select(l => Short(l.Context.TraceId.ToHexString())));
            Console.WriteLine(
                $"{span.DisplayName,-22} trace {Short(span.TraceId.ToHexString())}  " +
                $"span {Short(span.SpanId.ToHexString())}  parent {parent,-8}  links [{links}]");
        }
    };

    private static string Short(string id) => id[..8];
}
