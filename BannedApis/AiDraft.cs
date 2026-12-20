namespace BannedApis;

// A typical first draft from a coding assistant: it compiles and works on a laptop.
public static class AiDraft
{
    public static string GetGreeting(string user)
    {
        var client = new HttpClient();
        int hour = DateTime.Now.Hour;
        string name = client.GetStringAsync($"https://users.example/users/{user}").Result;
        return $"{(hour < 12 ? "Good morning" : "Hello")}, {name}";
    }
}
