using System.ClientModel;
using A2A;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.A2A;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.AI;
using OpenAI;

string? apiKey = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY");
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.Error.WriteLine("Set the OPENROUTER_API_KEY environment variable before running this sample.");
    return 1;
}

string model = Environment.GetEnvironmentVariable("OPENROUTER_MODEL") ?? "openai/gpt-6-luna";
IChatClient chatClient = new OpenAIClient(
        new ApiKeyCredential(apiKey),
        new OpenAIClientOptions { Endpoint = new Uri("https://openrouter.ai/api/v1") })
    .GetChatClient(model)
    .AsIChatClient();

// The "remote" agent. It runs in this process only to keep the sample to one project.
const string RemoteUrl = "http://localhost:5217";
await using WebApplication remoteHost = await RemoteAgentHost.StartAsync(chatClient, RemoteUrl);

// 1. Discover the remote agent from its agent card and get it as an A2AAgent.
A2ACardResolver resolver = new(new Uri(RemoteUrl));
string[] allowedHosts = ["localhost:5217"];
A2AAgentOptions localHttp = new() { AllowAgentCardHostsInsecureHttp = true }; // plain http: local demo only

A2AAgent contractReview = await resolver.GetAIAgentAsync(allowedHosts, localHttp);
Console.WriteLine($"[1] Connected: {contractReview.Name} ({contractReview.GetType().Name}) - {contractReview.Description}");

// 2. Call it like any other AIAgent.
AgentResponse answer = await contractReview.RunAsync("Does a 5-year auto-renewal clause need legal approval?");
Console.WriteLine($"[2] RunAsync: {answer.Text}");

// 3. Multi-turn: one session keeps the remote conversation (A2A context id).
AgentSession session = await contractReview.CreateSessionAsync();
await contractReview.RunAsync("Remember this: the supplier is Fabrikam and the liability cap is 2 million EUR.", session);
string? contextAfterTurn1 = ((A2AAgentSession)session).ContextId;
AgentResponse followUp = await contractReview.RunAsync("Which supplier and which cap did I mention?", session);
string? contextAfterTurn2 = ((A2AAgentSession)session).ContextId;
Console.WriteLine($"[3] Follow-up: {followUp.Text}");
Console.WriteLine($"    Context id set: {contextAfterTurn1 is not null}, same on both turns: {contextAfterTurn1 == contextAfterTurn2}");

// 4. Delegation: a local agent uses the remote agent as a function tool.
AIAgent procurement = new ChatClientAgent(chatClient, new ChatClientAgentOptions
{
    Name = "Procurement",
    ChatOptions = new ChatOptions
    {
        Instructions = "You answer procurement questions in one short sentence. Always consult the ContractReview tool about contract terms.",
        Tools = [contractReview.AsAIFunction()],
        MaxOutputTokens = 400,
    },
});
AgentResponse delegated = await procurement.RunAsync("Can we sign a contract with an unlimited liability clause?");
foreach (FunctionCallContent call in delegated.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>())
{
    Console.WriteLine($"[4] Tool called: {call.Name}");
}
Console.WriteLine($"    Procurement: {delegated.Text}");

// 5. The allow-list: a card that points at a host you did not list is refused.
try
{
    await resolver.GetAIAgentAsync(["legal.contoso.com"], localHttp);
    Console.WriteLine("[5] Unexpected: the agent was created.");
}
catch (Exception ex)
{
    Console.WriteLine($"[5] Blocked ({ex.GetType().Name}): {ex.Message}");
}

await remoteHost.StopAsync();
return 0;
