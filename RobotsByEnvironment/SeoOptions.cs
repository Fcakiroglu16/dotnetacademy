namespace RobotsByEnvironment;

public sealed class SeoOptions
{
    public bool AllowIndexing { get; set; }

    // Taken from configuration, never from the request's Host header.
    public string CanonicalHost { get; set; } = "";
}
