using System.ClientModel;
using System.Net;
using System.Text;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Agents.AI.Workflows.Declarative;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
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

// A tiny local inventory API so the sample needs no external service.
// It answers on two host names: localhost and 127.0.0.1.
int apiHits = 0;
using HttpListener inventoryApi = new();
inventoryApi.Prefixes.Add("http://localhost:5218/");
inventoryApi.Prefixes.Add("http://127.0.0.1:5218/");
inventoryApi.Start();
_ = Task.Run(async () =>
{
    while (inventoryApi.IsListening)
    {
        HttpListenerContext context = await inventoryApi.GetContextAsync();
        Interlocked.Increment(ref apiHits);
        byte[] json = Encoding.UTF8.GetBytes("""{"sku":"KB-104","name":"Mechanical keyboard","inStock":7,"warehouse":"Izmir"}""");
        context.Response.ContentType = "application/json";
        await context.Response.OutputStream.WriteAsync(json);
        context.Response.Close();
    }
});

// The application owns the HTTP pipeline and the list of hosts a workflow may call.
ServiceCollection services = new();
services.AddHttpClient("WorkflowHttp")
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
    })
    .SetHandlerLifetime(TimeSpan.FromMinutes(5));
using ServiceProvider serviceProvider = services.BuildServiceProvider();

DefaultHttpRequestHandler httpRequestHandler = new(
    ["localhost:5218"],
    serviceProvider.GetRequiredService<IHttpMessageHandlerFactory>(),
    "WorkflowHttp");

DeclarativeWorkflowOptions options = new(new ChatClientAgentProvider(chatClient, new Dictionary<string, string>
{
    ["StockAgent"] = "You answer stock questions using only the JSON data in the conversation.",
}))
{
    HttpRequestHandler = httpRequestHandler,
};

string yaml = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "stock-check.yaml"));

Console.WriteLine("== Run 1: workflow calls http://localhost:5218 (on the allowed list)");
await RunAsync(yaml);
Console.WriteLine($"   Inventory API requests so far: {apiHits}");

Console.WriteLine("== Run 2: same workflow, URL changed to http://127.0.0.1:5218 (not on the list)");
await RunAsync(yaml.Replace("localhost:5218", "127.0.0.1:5218"));
Console.WriteLine($"   Inventory API requests so far: {apiHits}");

inventoryApi.Stop();
return 0;

async Task RunAsync(string workflowYaml)
{
    Workflow workflow = DeclarativeWorkflowBuilder.Build<string>(new StringReader(workflowYaml), options);
    await using StreamingRun run = await InProcessExecution.RunStreamingAsync(workflow, "Check stock for KB-104");
    await foreach (WorkflowEvent workflowEvent in run.WatchStreamAsync())
    {
        switch (workflowEvent)
        {
            case DeclarativeActionInvokedEvent invoked:
                Console.WriteLine($"   action   {invoked.ActionType} ({invoked.ActionId})");
                break;
            case AgentResponseEvent agentResponse:
                Console.WriteLine($"   output   {agentResponse.Response.Text}");
                break;
            case ExecutorFailedEvent failed:
                Console.WriteLine($"   FAILED   {failed.ExecutorId}: {failed.Data?.GetType().Name}: {failed.Data?.Message}");
                break;
        }
    }
}
