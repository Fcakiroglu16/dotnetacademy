using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows.Declarative;
using Microsoft.Extensions.AI;

// Lets a declarative workflow run its agent actions on any IChatClient.
// Conversations live in memory; the agent name from the YAML selects the instructions.
internal sealed class ChatClientAgentProvider(IChatClient chatClient, IReadOnlyDictionary<string, string> instructionsByAgent)
    : ResponseAgentProvider
{
    private readonly ConcurrentDictionary<string, List<ChatMessage>> _conversations = new();

    public override Task<string> CreateConversationAsync(CancellationToken cancellationToken = default)
    {
        string id = Guid.NewGuid().ToString("N");
        _conversations[id] = [];
        return Task.FromResult(id);
    }

    public override Task<ChatMessage> CreateMessageAsync(string conversationId, ChatMessage conversationMessage, CancellationToken cancellationToken = default)
    {
        conversationMessage.MessageId ??= Guid.NewGuid().ToString("N");
        _conversations.GetOrAdd(conversationId, _ => []).Add(conversationMessage);
        return Task.FromResult(conversationMessage);
    }

    public override Task<ChatMessage> GetMessageAsync(string conversationId, string messageId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_conversations[conversationId].First(m => m.MessageId == messageId));

    public override async IAsyncEnumerable<ChatMessage> GetMessagesAsync(string conversationId, int? limit = null, string? after = null, string? before = null, bool newestFirst = false, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        IEnumerable<ChatMessage> messages = _conversations.GetOrAdd(conversationId, _ => []).ToArray();
        if (newestFirst) { messages = messages.Reverse(); }
        foreach (ChatMessage message in limit is null ? messages : messages.Take(limit.Value))
        {
            yield return message;
        }
        await Task.CompletedTask;
    }

    public override async IAsyncEnumerable<AgentResponseUpdate> InvokeAgentAsync(string agentId, string? agentVersion, string? conversationId, IEnumerable<ChatMessage>? messages, IDictionary<string, object?>? inputArguments, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        List<ChatMessage> history = _conversations.GetOrAdd(conversationId ?? Guid.NewGuid().ToString("N"), _ => []);
        history.AddRange(messages ?? []);

        ChatClientAgent agent = new(chatClient, new ChatClientAgentOptions
        {
            Name = agentId,
            ChatOptions = new ChatOptions { Instructions = instructionsByAgent[agentId], MaxOutputTokens = 400 },
        });

        List<AgentResponseUpdate> updates = [];
        await foreach (AgentResponseUpdate update in agent.RunStreamingAsync(history.ToArray(), cancellationToken: cancellationToken))
        {
            updates.Add(update);
            yield return update;
        }
        history.AddRange(updates.ToAgentResponse().Messages);
    }
}
