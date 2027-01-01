using System.Diagnostics;
using CrashReports;

// Child: the process that is about to die.
if (args is ["crash", var crashMode])
{
    CrashModes.Run(crashMode);
    return 0;
}

// Parent: crash a copy of this app in several ways and read what each one left behind.
string root = Directory.CreateTempSubdirectory("crash-demo-").FullName;
Console.WriteLine($"Report root: {root}");

foreach (string mode in CrashModes.All)
{
    string reportDir = Directory.CreateDirectory(Path.Combine(root, mode)).FullName;
    (int exitCode, bool reportOnStderr) = RunChild(mode, reportDir);
    CrashReport? report = CrashReport.ReadNewest(reportDir);

    Console.WriteLine();
    Console.WriteLine($"[{mode}] exit code {exitCode}, report on stderr: {reportOnStderr}");
    if (report is null)
    {
        Console.WriteLine("  no JSON report");
        continue;
    }

    Console.WriteLine($"  file:      {report.FileName}");
    Console.WriteLine($"  signal:    {report.Signal}");
    Console.WriteLine($"  exception: {report.ExceptionType ?? "(none)"}");
    foreach (string frame in report.TopFrames)
        Console.WriteLine($"  at {frame}");
}

return 0;

// Synchronous on purpose: an async Main would rethrow the child's exception
// from TaskAwaiter, and the report would show that rethrow site.
static (int ExitCode, bool ReportOnStderr) RunChild(string mode, string reportDir)
{
    var start = new ProcessStartInfo(Environment.ProcessPath!)
    {
        RedirectStandardError = true,
        RedirectStandardOutput = true,
    };
    if (Path.GetFileNameWithoutExtension(start.FileName) == "dotnet")
        start.ArgumentList.Add(typeof(CrashModes).Assembly.Location);
    start.ArgumentList.Add("crash");
    start.ArgumentList.Add(mode);

    // The two settings that turn the in-process crash report on.
    start.Environment["DOTNET_EnableCrashReport"] = "1";
    start.Environment["DOTNET_CrashReportRootPath"] = reportDir;

    using Process child = Process.Start(start)!;
    Task<string> stderr = child.StandardError.ReadToEndAsync();
    Task<string> stdout = child.StandardOutput.ReadToEndAsync();

    if (mode == "killed")
    {
        Thread.Sleep(500);
        child.Kill(); // SIGKILL on Linux and macOS, like an out-of-memory kill
    }

    child.WaitForExit();
    stdout.Wait();
    return (child.ExitCode, stderr.Result.Contains(".NET Crash Report"));
}
