using System.Diagnostics;

if (args is ["validate", string header])
{
    if (!header.Split(',').Contains("sku", StringComparer.Ordinal))
    {
        Console.Error.WriteLine("missing sku column");
        return 4;
    }

    Console.WriteLine("accepted");
    return 0;
}

ProcessTextOutput valid = await ValidateAsync("order number,sku,quantity");
ProcessTextOutput invalid = await ValidateAsync("order number,quantity");

if (valid.ExitStatus.ExitCode != 0 || valid.StandardOutput.TrimEnd() != "accepted" ||
    !string.IsNullOrWhiteSpace(valid.StandardError) ||
    invalid.ExitStatus.ExitCode != 4 || invalid.StandardError.TrimEnd() != "missing sku column" ||
    !string.IsNullOrWhiteSpace(invalid.StandardOutput))
    throw new InvalidOperationException("The manifest validator returned an unexpected result.");

Console.WriteLine($"Valid manifest: {valid.StandardOutput.TrimEnd()}");
Console.WriteLine($"Invalid manifest: rejected ({invalid.ExitStatus.ExitCode}), {invalid.StandardError.TrimEnd()}");
return 0;

static Task<ProcessTextOutput> ValidateAsync(string header)
{
    string host = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet";
    return Process.RunAndCaptureTextAsync(host,
        [typeof(Program).Assembly.Location, "validate", header]);
}
