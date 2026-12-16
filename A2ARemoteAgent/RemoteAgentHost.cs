using A2A;
using A2A.AspNetCore;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// Plays the part of "another team's agent": a contract-review agent exposed over A2A on localhost.
// In real life this process belongs to someone else and can be written in any language.
internal static class RemoteAgentHost
{
    public static async Task<WebApplication> StartAsync(IChatClient chatClient, string url)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.WebHost.UseUrls(url);

        AIAgent agent = new ChatClientAgent(chatClient, new ChatClientAgentOptions
        {
            Name = "ContractReview",
            Description = "Reviews contract clauses for the legal team.",
            ChatOptions = new ChatOptions
            {
                Instructions = "You are the legal team's contract reviewer. Answer in one short sentence.",
                MaxOutputTokens = 400,
            },
        });

        AgentCard card = new()
        {
            Name = agent.Name!,
            Description = agent.Description!,
            Version = "1.0.0",
            DefaultInputModes = ["text/plain"],
            DefaultOutputModes = ["text/plain"],
            Capabilities = new AgentCapabilities { Streaming = true },
            SupportedInterfaces = [new AgentInterface { Url = url, ProtocolBinding = "JSONRPC", ProtocolVersion = "1.0" }],
            Skills = [new A2A.AgentSkill { Id = "review-clause", Name = "Review a clause", Description = "Says whether a contract clause needs legal approval.", Tags = ["legal"] }],
        };

        // Keep sessions between requests so a caller can hold a multi-turn conversation.
        builder.Services.AddKeyedSingleton<AgentSessionStore>(agent.Name, new InMemoryAgentSessionStore());
        builder.AddA2AServer(agent);

        WebApplication app = builder.Build();
        app.MapA2AJsonRpc(agent, "/");
        app.MapWellKnownAgentCard(card);

        await app.StartAsync();
        return app;
    }
}
