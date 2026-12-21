using System.Text.Json;

namespace WebhookSignatures;

/// <summary>The raw delivery: headers and the exact body bytes the sender signed.</summary>
public sealed record WebhookMessage(string Id, string Timestamp, string Signature, byte[] Body)
{
    public static async ValueTask<WebhookMessage> BindAsync(HttpContext context)
    {
        using var buffer = new MemoryStream();
        await context.Request.Body.CopyToAsync(buffer, context.RequestAborted);
        var headers = context.Request.Headers;
        return new WebhookMessage(
            headers["webhook-id"].ToString(),
            headers["webhook-timestamp"].ToString(),
            headers["webhook-signature"].ToString(),
            buffer.ToArray());
    }

    public T? ReadJson<T>() => JsonSerializer.Deserialize<T>(Body, JsonSerializerOptions.Web);
}
