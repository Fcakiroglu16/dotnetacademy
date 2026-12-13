# Securing an ASP.NET Core MCP Server with JWT Bearer Tokens

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[Securing an ASP.NET Core MCP Server with JWT Bearer Tokens](https://dotnetacademy.dev/lesson/securing-an-aspnet-core-mcp-server-with-jwt-bearer-tokens/485).

```csharp
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => { /* issuer, audience, signing key, ClockSkew */ });

builder.Services
    .AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<PlatformTools>()
    .AddAuthorizationFilters();

app.MapMcp("/mcp").RequireAuthorization();

[McpServerTool(Name = "cloud_costs")]
[Authorize(Roles = "Management")]
public string CloudCosts(string month) => ...;
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- No identity provider, cloud account or LLM: the sample signs its own tokens with a random in-memory key

## Projects

| Project | What it shows |
| --- | --- |
| `McpJwt.Server` | MCP server (ModelContextProtocol.AspNetCore 2.4.1) behind `AddJwtBearer`, role-based tool authorization, an audit log that names the user, a demo client with a token provider that renews before expiry |
| `McpJwt.Tests` | Seven xUnit tests: bearer challenge, hidden and refused tools, audit entry, rejected tokens (expired, wrong audience, tampered, foreign key), `ClockSkew`, token renewal |

## Run

```bash
dotnet run --project McpJwt.Server
dotnet test
```
