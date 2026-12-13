using System.Net.Http.Json;

namespace Idempotency.Api;

/// <summary>What a client sees: status code, the body and whether the server replayed a stored response.</summary>
public sealed record OrderAttempt(int Status, string Body, bool Replayed);

/// <summary>A small client the demo and the tests share.</summary>
public sealed class OrdersClient(HttpClient http)
{
    public async Task<OrderAttempt> PostAsync(CreateOrder order, string? key, string user = "alice")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/orders") { Content = JsonContent.Create(order) };
        request.Headers.Add(IdempotencyFilter<CreateOrder>.UserHeader, user);
        if (key is not null)
        {
            request.Headers.Add(IdempotencyFilter<CreateOrder>.KeyHeader, key);
        }

        using var response = await http.SendAsync(request);
        return new OrderAttempt(
            (int)response.StatusCode,
            await response.Content.ReadAsStringAsync(),
            response.Headers.Contains(IdempotencyFilter<CreateOrder>.ReplayedHeader));
    }

    public Task<int> CountAsync() => http.GetFromJsonAsync<int>("/orders/count");
}
