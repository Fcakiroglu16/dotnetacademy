using System.Diagnostics;
using System.Threading.Channels;
using ActivityLinks;

using var listener = Telemetry.PrintSpans();
ActivitySource.AddActivityListener(listener);

var queue = Channel.CreateUnbounded<ExportJob>();

// API side: each request queues a job, answers 202 and its span ends.
Console.WriteLine("--- API: four requests queue export jobs");
for (var id = 1; id <= 4; id++)
{
    using var request = Telemetry.Source.StartActivity("POST /exports", ActivityKind.Server);
    await queue.Writer.WriteAsync(new ExportJob(id, request!.Id!));
}
queue.Writer.Complete();

// Worker side: later, no Activity.Current, only the queued messages.
var jobs = await queue.Reader.ReadAllAsync().ToArrayAsync();
Console.WriteLine($"--- worker: Activity.Current is {(Activity.Current is null ? "null" : "set")}");
Console.WriteLine($"--- worker: job 1 traceparent {jobs[0].TraceParent}");

ExportWorker.RunWithoutContext(jobs[0]);
ExportWorker.RunAsChild(jobs[1]);
ExportWorker.RunBatchWithLinks(jobs[2..]);
