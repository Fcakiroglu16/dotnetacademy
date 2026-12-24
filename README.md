# Traces Across Background Work: ActivityContext and ActivityLink

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[Traces Across Background Work: ActivityContext and ActivityLink](https://dotnetacademy.dev/lesson/traces-across-background-work-activitycontext-and-activitylink-in-net/508).

```csharp
// The queue message carries the request's W3C traceparent.
var requestContext = ActivityContext.Parse(job.TraceParent, traceState: null);

// Child: join the request's trace.
Source.StartActivity("export (child)", ActivityKind.Consumer, parentContext: requestContext);

// Link: own trace, pointing back at every request in the batch.
Source.StartActivity("export batch (links)", ActivityKind.Consumer, parentContext: default, links: links);
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- No packages: `System.Diagnostics` only; an `ActivityListener` prints the spans instead of an exporter

## Projects

| Project | What it shows |
| --- | --- |
| `ActivityLinks` | Four API request spans queue jobs on a `Channel`; the worker handles one with no context (new trace), one as a child of its request (same trace) and two in a batch span that links to both requests |

## Run

```bash
dotnet run --project ActivityLinks
```
