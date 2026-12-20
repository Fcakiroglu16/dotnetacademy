using Microsoft.AspNetCore.OutputCaching;

namespace OutputCacheTags;

// Adds a tag per route value, e.g. "sku:A", to every response this endpoint caches.
public sealed class SkuTagPolicy : IOutputCachePolicy
{
    public ValueTask CacheRequestAsync(OutputCacheContext context, CancellationToken cancellationToken)
    {
        if (context.HttpContext.Request.RouteValues["sku"] is string sku)
        {
            context.Tags.Add($"sku:{sku}");
        }
        return ValueTask.CompletedTask;
    }

    public ValueTask ServeFromCacheAsync(OutputCacheContext context, CancellationToken cancellationToken) => ValueTask.CompletedTask;

    public ValueTask ServeResponseAsync(OutputCacheContext context, CancellationToken cancellationToken) => ValueTask.CompletedTask;
}
