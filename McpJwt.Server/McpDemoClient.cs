using System.Net.Http.Headers;
using System.Text;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace McpJwt.Server;

/// <summary>Small helpers the demo and the tests share to talk to the MCP endpoint.</summary>
public static class McpDemoClient
{
    /// <summary>Connects with a fixed "Authorization: Bearer" header, the way a static API key would be sent.</summary>
    public static Task<McpClient> ConnectWithFixedTokenAsync(Uri endpoint, string token)
    {
        var http = new HttpClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return ConnectAsync(endpoint, http);
    }

    /// <summary>Connects through a handler that asks the token provider before every request.</summary>
    public static Task<McpClient> ConnectWithTokenProviderAsync(Uri endpoint, CachingTokenProvider tokens) =>
        ConnectAsync(endpoint, new HttpClient(new BearerTokenHandler(tokens)));

    private static Task<McpClient> ConnectAsync(Uri endpoint, HttpClient http)
    {
        var transport = new HttpClientTransport(
            new HttpClientTransportOptions { Endpoint = endpoint, TransportMode = HttpTransportMode.StreamableHttp },
            http,
            loggerFactory: null,
            ownsHttpClient: true);
        return McpClient.CreateAsync(transport);
    }

    public static async Task<string[]> ToolNamesAsync(this McpClient client) =>
        (await client.ListToolsAsync()).Select(tool => tool.Name).Order().ToArray();

    public static async Task<string> CallTextAsync(this McpClient client, string tool, Dictionary<string, object?>? args = null)
    {
        var result = await client.CallToolAsync(tool, args ?? []);
        var text = string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
        return result.IsError == true ? $"error: {text}" : text;
    }

    /// <summary>Sends a raw MCP initialize request and returns the status code and the WWW-Authenticate header.</summary>
    public static async Task<(int Status, string Challenge)> RawInitializeAsync(Uri endpoint, string? token)
    {
        using var http = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(
                """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"raw","version":"1.0"}}}""",
                Encoding.UTF8,
                "application/json"),
        };
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.Accept.ParseAdd("text/event-stream");
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        using var response = await http.SendAsync(request);
        return ((int)response.StatusCode, string.Join(", ", response.Headers.WwwAuthenticate.Select(h => h.ToString())));
    }
}
