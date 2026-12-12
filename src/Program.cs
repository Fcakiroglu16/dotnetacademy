using System.Diagnostics;

if (args is ["worker"])
{
    Console.WriteLine("report prepared");
    Console.Error.WriteLine("one row skipped");
    return 7;
}

string assembly = typeof(Program).Assembly.Location;
ProcessTextOutput result = await Process.RunAndCaptureTextAsync(
    "dotnet", [assembly, "worker"]);

if (result.StandardOutput.TrimEnd() != "report prepared" ||
    result.StandardError.TrimEnd() != "one row skipped" ||
    result.ExitStatus.ExitCode != 7)
{
    throw new InvalidOperationException("Unexpected child process result.");
}

Console.WriteLine($"stdout: {result.StandardOutput.TrimEnd()}");
Console.WriteLine($"stderr: {result.StandardError.TrimEnd()}");
Console.WriteLine($"Exit code: {result.ExitStatus.ExitCode}");
return 0;
