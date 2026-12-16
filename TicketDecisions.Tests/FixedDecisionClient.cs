using Microsoft.Extensions.AI;

namespace TicketDecisions.Tests;

// Returns the answers it was given, so a test controls every probability exactly.
public sealed class FixedDecisionClient(params DecisionAnswer[] answers) : IDecisionClient
{
    public DecisionRequest? LastRequest { get; private set; }

    public Task<DecisionResponse> GetDecisionAsync(
        DecisionRequest request, DecisionOptions? options = null, CancellationToken cancellationToken = default)
    {
        LastRequest = request;
        return Task.FromResult(new DecisionResponse([.. answers]) { ModelId = "fixed" });
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
}
