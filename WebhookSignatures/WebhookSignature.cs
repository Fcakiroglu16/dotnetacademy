using System.Security.Cryptography;
using System.Text;

namespace WebhookSignatures;

/// <summary>Standard Webhooks signing: HMAC-SHA256 over "{id}.{timestamp}.{body}".</summary>
public static class WebhookSignature
{
    public static string Sign(string secret, string id, string timestamp, byte[] body)
    {
        var key = Convert.FromBase64String(secret["whsec_".Length..]);
        byte[] content = [.. Encoding.UTF8.GetBytes($"{id}.{timestamp}."), .. body];
        return "v1," + Convert.ToBase64String(HMACSHA256.HashData(key, content));
    }

    public static bool Matches(string secret, WebhookMessage message)
    {
        var expected = Encoding.UTF8.GetBytes(Sign(secret, message.Id, message.Timestamp, message.Body));

        // The header may carry several signatures (secret rotation), separated by spaces.
        foreach (var candidate in message.Signature.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (CryptographicOperations.FixedTimeEquals(expected, Encoding.UTF8.GetBytes(candidate)))
            {
                return true;
            }
        }

        return false;
    }
}
