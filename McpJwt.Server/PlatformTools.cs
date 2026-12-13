using System.Collections.Concurrent;
using System.ComponentModel;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;

namespace McpJwt.Server;

/// <summary>Records who called which tool, so the demo and the tests can read it back.</summary>
public sealed class AuditLog
{
    private readonly ConcurrentQueue<string> _entries = new();

    public IReadOnlyCollection<string> Entries => _entries.ToArray();

    public void Add(string entry) => _entries.Enqueue(entry);
}

[McpServerToolType]
public sealed class PlatformTools(IHttpContextAccessor httpContextAccessor, AuditLog audit)
{
    private string CurrentUser => httpContextAccessor.HttpContext?.User.Identity?.Name ?? "(anonymous)";

    [McpServerTool(Name = "list_projects"), Description("Lists the projects of the platform team.")]
    public string ListProjects()
    {
        audit.Add($"list_projects called by {CurrentUser}");
        return "Apollo, Borealis, Cygnus";
    }

    [McpServerTool(Name = "cloud_costs"), Description("Returns the cloud costs of a month, e.g. 2026-11.")]
    [Authorize(Roles = "Management")]
    public string CloudCosts(string month)
    {
        audit.Add($"cloud_costs called by {CurrentUser}");
        return $"Cloud costs for {month}: 64,730 EUR";
    }
}
