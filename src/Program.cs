string? mode = Environment.GetEnvironmentVariable("REPORT_MODE");
if (mode != "summary")
    throw new InvalidOperationException("Run with -e REPORT_MODE=summary.");

Console.WriteLine($"Report mode: {mode}");
