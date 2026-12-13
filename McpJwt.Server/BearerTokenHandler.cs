using System.Net.Http.Headers;
using Microsoft.IdentityModel.JsonWebTokens;

namespace McpJwt.Server;

/// <summary>
/// Caches one token and asks for a new one shortly before it expires.
/// In a real client this is the job of an OAuth library (MSAL, Duende.IdentityModel, ...).
/// </summary>
public sealed class CachingTokenProvider(Func<string> issueToken, TimeSpan renewBefore)
{
    private string? _token;
    private DateTime _expiresUtc;

    public int TokensIssued { get; private set; }

    public string GetToken()
    {
        if (_token is null || DateTime.UtcNow >= _expiresUtc - renewBefore)
        {
            _token = issueToken();
            _expiresUtc = new JsonWebToken(_token).ValidTo;
            TokensIssued++;
        }

        return _token;
    }
}

/// <summary>Puts a current token on every outgoing request, so the MCP client never holds a stale header.</summary>
public sealed class BearerTokenHandler(CachingTokenProvider tokens) : DelegatingHandler(new HttpClientHandler())
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetToken());
        return base.SendAsync(request, cancellationToken);
    }
}
