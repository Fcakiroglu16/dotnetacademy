using Microsoft.Extensions.DependencyInjection;

namespace CaptiveDependency;

// Scoped: one instance per request (per scope).
public sealed class RequestContext
{
    public string Id { get; } = Guid.NewGuid().ToString("N")[..6];
    public List<string> Users { get; } = [];
}

// Singleton that captures a scoped service: the bug.
public sealed class AuditLogger(RequestContext context)
{
    public string Log(string user)
    {
        context.Users.Add(user);
        return $"context {context.Id}, users [{string.Join(", ", context.Users)}]";
    }
}

// Singleton that opens a scope when it needs scoped work: the fix.
public sealed class CleanupJob(IServiceScopeFactory scopeFactory)
{
    public string RunOnce()
    {
        using IServiceScope scope = scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<RequestContext>();
        context.Users.Add("cleanup-job");
        return $"context {context.Id}, users [{string.Join(", ", context.Users)}]";
    }
}
