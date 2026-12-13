using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.IdentityModel.Tokens;

namespace McpJwt.Server;

public static class McpServerApp
{
    /// <summary>
    /// Builds an MCP server that only accepts signed JWT bearer tokens from <paramref name="issuer"/>.
    /// </summary>
    public static WebApplication Build(DemoTokenIssuer issuer, TimeSpan? clockSkew = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        // The demo prints denials itself; keep the SDK's own error logs out of the console output.
        builder.Logging.AddFilter("ModelContextProtocol", LogLevel.None);
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        builder.Services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = DemoTokenIssuer.Issuer,
                    ValidAudience = DemoTokenIssuer.Audience,
                    IssuerSigningKey = issuer.SigningKey,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    NameClaimType = "unique_name",
                    RoleClaimType = "role",
                    // null keeps the library default of five minutes
                    ClockSkew = clockSkew ?? TokenValidationParameters.DefaultClockSkew,
                };
            });
        builder.Services.AddAuthorization();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<AuditLog>();

        builder.Services
            .AddMcpServer()
            .WithHttpTransport(options => options.Stateless = true)
            .WithTools<PlatformTools>()
            .AddAuthorizationFilters();

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapMcp("/mcp").RequireAuthorization();
        return app;
    }

    public static Uri McpEndpoint(this WebApplication app)
    {
        var address = app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!
            .Addresses.First();
        return new Uri($"{address}/mcp");
    }
}
