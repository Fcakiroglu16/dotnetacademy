# A2A Agent in Microsoft Agent Framework: call a remote agent from .NET

![cover](cover.png)

Lesson: [A2A Agent in Microsoft Agent Framework: Call Remote Agents](https://dotnetacademy.dev/lesson/a2a-agent-in-microsoft-agent-framework-call-remote-agents/493)

`Microsoft.Agents.AI.A2A` turns any A2A-compliant remote agent into a regular `AIAgent`.
This sample starts a small "remote" contract-review agent on `http://localhost:5217`, then discovers it
from its agent card, calls it, keeps a multi-turn session, uses it as a function tool of a local agent,
and shows the allowed-hosts check refusing a card that points somewhere else.

```csharp
A2ACardResolver resolver = new(new Uri(RemoteUrl));
string[] allowedHosts = ["localhost:5217"];
A2AAgentOptions localHttp = new() { AllowAgentCardHostsInsecureHttp = true }; // plain http: local demo only

A2AAgent contractReview = await resolver.GetAIAgentAsync(allowedHosts, localHttp);
AgentResponse answer = await contractReview.RunAsync("Does a 5-year auto-renewal clause need legal approval?");
```

## Requirements

- .NET 11 SDK
- An [OpenRouter](https://openrouter.ai) API key (any OpenAI-compatible endpoint works the same way)

## Run

```bash
export OPENROUTER_API_KEY=<your key>
dotnet run --project A2ARemoteAgent
```

The model defaults to `openai/gpt-6-luna`; set `OPENROUTER_MODEL` to use another one.
