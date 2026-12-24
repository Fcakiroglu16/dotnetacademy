using System.Diagnostics;

namespace ActivityLinks;

// What a queue message carries: the job and the W3C traceparent of the request.
public sealed record ExportJob(int Id, string TraceParent);

public static class ExportWorker
{
    // Broken: nothing connects this span to the request that queued the job.
    public static void RunWithoutContext(ExportJob job)
    {
        using var span = Telemetry.Source.StartActivity("export (no context)", ActivityKind.Consumer);
        span?.SetTag("export.id", job.Id);
    }

    // Parent: the worker span joins the request's trace as its child.
    public static void RunAsChild(ExportJob job)
    {
        var requestContext = ActivityContext.Parse(job.TraceParent, traceState: null);

        using var span = Telemetry.Source.StartActivity(
            "export (child)", ActivityKind.Consumer, parentContext: requestContext);
        span?.SetTag("export.id", job.Id);
    }

    // Links: one batch span in its own trace, pointing back at every request.
    public static void RunBatchWithLinks(IReadOnlyList<ExportJob> batch)
    {
        var links = batch
            .Select(job => new ActivityLink(ActivityContext.Parse(job.TraceParent, traceState: null)))
            .ToList();

        using var span = Telemetry.Source.StartActivity(
            "export batch (links)", ActivityKind.Consumer, parentContext: default, links: links);
        span?.SetTag("export.count", batch.Count);
    }
}
