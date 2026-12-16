# Microsoft Agent Framework Workflows: Allowed Hosts for HTTP Calls

![cover](cover.png)

Lesson: [Microsoft Agent Framework Workflows: Allowed Hosts for HTTP Calls](https://dotnetacademy.dev/lesson/microsoft-agent-framework-workflows-allowed-hosts-for-http-calls/494)

A declarative workflow can call HTTP APIs with `HttpRequestAction`. `DefaultHttpRequestHandler` takes the
list of hosts the workflow is allowed to reach; anything else fails before a request is sent.
The sample runs the same YAML workflow twice against a tiny local inventory API: once on an allowed host
(an agent then answers from the JSON), once on a host that is not on the list.

```csharp
DefaultHttpRequestHandler httpRequestHandler = new(
    ["localhost:5218"],
    serviceProvider.GetRequiredService<IHttpMessageHandlerFactory>(),
    "WorkflowHttp");
```

## Requirements

- .NET 11 SDK
- An [OpenRouter](https://openrouter.ai) API key (any OpenAI-compatible endpoint works the same way)

## Run

```bash
export OPENROUTER_API_KEY=<your key>
dotnet run --project WorkflowHttpAllowList
```

The model defaults to `openai/gpt-6-luna`; set `OPENROUTER_MODEL` to use another one.
