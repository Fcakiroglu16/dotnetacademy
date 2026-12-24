using System.Diagnostics;

namespace RequestAbortedDemo;

// Prints every line with the time since the sample started, so the order of
// client and server events is visible in the console.
public static class Log
{
    private static readonly Stopwatch Clock = Stopwatch.StartNew();

    public static void Write(string who, string message) =>
        Console.WriteLine($"[{Clock.ElapsedMilliseconds,5} ms] {who,-6} {message}");
}
