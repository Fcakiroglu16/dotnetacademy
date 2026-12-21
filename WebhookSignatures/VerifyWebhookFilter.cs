using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace WebhookSignatures;

public sealed class WebhookOptions
{
    public string Secret { get; set; } = "";
    public TimeSpan Tolerance { get; set; } = TimeSpan.FromMinutes(5);
}

public sealed class VerifyWebhookFilter(IOptions<WebhookOptions> options, TimeProvider time) : IEndpointFilter
{
    // In-memory for the demo; use a shared store when you run more than one instance.
    private static readonly ConcurrentDictionary<string, bool> Seen = new();

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var message = context.Arguments.OfType<WebhookMessage>().Single();
        var settings = options.Value;

        if (!long.TryParse(message.Timestamp, out var unix) ||
            (time.GetUtcNow() - DateTimeOffset.FromUnixTimeSeconds(unix)).Duration() > settings.Tolerance)
        {
            return Results.Problem("Timestamp missing or outside the tolerance.", statusCode: 401);
        }

        if (!WebhookSignature.Matches(settings.Secret, message))
        {
            return Results.Problem("Signature does not match.", statusCode: 401);
        }

        if (!Seen.TryAdd(message.Id, true))
        {
            context.HttpContext.Response.Headers["Webhook-Duplicate"] = "true";
            return Results.Ok();
        }

        try
        {
            return await next(context);
        }
        catch
        {
            Seen.TryRemove(message.Id, out _); // let the provider's retry run the handler again
            throw;
        }
    }
}
