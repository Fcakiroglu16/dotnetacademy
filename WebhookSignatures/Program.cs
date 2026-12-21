using System.Security.Cryptography;
using System.Text;
using WebhookSignatures;

// The provider shows you this secret once; here we make one for the demo.
var secret = "whsec_" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));
var wrongSecret = "whsec_" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));

await using var app = WebhookApp.Build(secret);
await app.StartAsync();
using var http = new HttpClient { BaseAddress = app.BaseAddress() };

var body = """{"orderId":"A-1001","amount":49.90}""";
var now = DateTimeOffset.UtcNow;

await Send("1) Signed delivery", "msg_1", now, body, secret);
await Send("2) Same delivery again", "msg_1", now, body, secret);
await Send("3) Body changed after signing", "msg_2", now, body, secret, sentBody: body.Replace("49.90", "0.01"));
await Send("4) Signed with another secret", "msg_3", now, body, wrongSecret);
await Send("5) Captured 10 minutes ago", "msg_4", now.AddMinutes(-10), body, secret);

Console.WriteLine($"Orders shipped: {app.Services.GetRequiredService<Fulfilment>().Shipped}");
await app.StopAsync();

async Task Send(string label, string id, DateTimeOffset at, string signedBody, string key, string? sentBody = null)
{
    var timestamp = at.ToUnixTimeSeconds().ToString();
    var signature = WebhookSignature.Sign(key, id, timestamp, Encoding.UTF8.GetBytes(signedBody));

    using var request = new HttpRequestMessage(HttpMethod.Post, "/webhooks/payments")
    {
        Content = new StringContent(sentBody ?? signedBody, Encoding.UTF8, "application/json"),
    };
    request.Headers.Add("webhook-id", id);
    request.Headers.Add("webhook-timestamp", timestamp);
    request.Headers.Add("webhook-signature", signature);

    using var response = await http.SendAsync(request);
    var duplicate = response.Headers.Contains("Webhook-Duplicate") ? "  Webhook-Duplicate: true" : "";
    Console.WriteLine($"{label,-32} {(int)response.StatusCode}{duplicate}");
}
