using System.Text.Json;

namespace CrashReports;

public sealed record CrashReport(
    string FileName, string Signal, string? ExceptionType, IReadOnlyList<string> TopFrames)
{
    // The runtime writes <root>/.dotnet/crash-reports/report-<id>-<pid>.crashreport.json
    public static CrashReport? ReadNewest(string root)
    {
        FileInfo? file = new DirectoryInfo(root)
            .EnumerateFiles("*.crashreport.json", SearchOption.AllDirectories)
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .FirstOrDefault();
        if (file is null) return null;

        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(file.FullName));
        JsonElement crashed = doc.RootElement.GetProperty("payload").GetProperty("threads")
            .EnumerateArray()
            .First(t => t.GetProperty("crashed").GetString() == "true");

        string? exceptionType = crashed.TryGetProperty("managed_exception_type", out var type)
            ? type.GetString()
            : null;

        List<string> frames = crashed.GetProperty("stack_frames").EnumerateArray()
            .Where(f => f.TryGetProperty("method_name", out _))
            .Take(4)
            .Select(Describe)
            .ToList();

        string signal = doc.RootElement.GetProperty("parameters").GetProperty("signal").GetString()!;
        return new CrashReport(file.Name, signal, exceptionType, frames);
    }

    static string Describe(JsonElement frame)
    {
        string name = frame.GetProperty("method_name").GetString()!;
        if (frame.TryGetProperty("il_offset", out var offset))
            return $"{name} + IL {offset.GetString()}";
        // Stack overflows are folded: one frame plus how often it repeated.
        return frame.TryGetProperty("stack_overflow_repeat_count", out var repeat)
            ? $"{name} (repeated {repeat.GetString()} times)"
            : name;
    }
}
