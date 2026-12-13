using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace McpJwt.Server;

/// <summary>
/// A tiny local token issuer for the demo. It plays the role of an identity provider:
/// it signs JWTs with a symmetric key that exists only in memory for this process.
/// In production the server would trust keys published by a real issuer (Entra ID, Keycloak, ...).
/// </summary>
public sealed class DemoTokenIssuer
{
    public const string Issuer = "https://demo-issuer.local";
    public const string Audience = "mcp-demo-api";

    private readonly JsonWebTokenHandler _handler = new();

    public DemoTokenIssuer()
    {
        // A fresh random key per process: nothing secret is ever written to disk or source control.
        SigningKey = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32)) { KeyId = "demo-key" };
    }

    public SymmetricSecurityKey SigningKey { get; }

    public string CreateToken(
        string userName,
        IEnumerable<string> roles,
        TimeSpan lifetime,
        string audience = Audience,
        DateTime? notBefore = null)
    {
        var start = notBefore ?? DateTime.UtcNow;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userName),
            new("unique_name", userName),
        };
        claims.AddRange(roles.Select(role => new Claim("role", role)));

        return _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = start,
            NotBefore = start,
            Expires = start + lifetime,
            SigningCredentials = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256),
        });
    }

    /// <summary>Returns the same token with the last character of its signature changed.</summary>
    public static string Tamper(string token)
    {
        var last = token[^1];
        return token[..^1] + (last == 'A' ? 'B' : 'A');
    }
}
