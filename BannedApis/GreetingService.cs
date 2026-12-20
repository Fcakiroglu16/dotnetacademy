namespace BannedApis;

// The version the banned-API messages steer you to.
public sealed class GreetingService(HttpClient http, TimeProvider time)
{
    public async Task<string> GetGreetingAsync(string user, CancellationToken cancellationToken = default)
    {
        int hour = time.GetUtcNow().Hour;
        string name = await http.GetStringAsync($"/users/{user}", cancellationToken);
        return $"{(hour < 12 ? "Good morning" : "Hello")}, {name}";
    }
}
