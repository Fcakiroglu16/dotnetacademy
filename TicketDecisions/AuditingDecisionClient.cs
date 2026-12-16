using Microsoft.Extensions.AI;

namespace TicketDecisions;

// Middleware: wraps any IDecisionClient and records one line per call.
public sealed class AuditingDecisionClient(IDecisionClient innerClient, ICollection<string> log)
    : DelegatingDecisionClient(innerClient)
{
    public override async Task<DecisionResponse> GetDecisionAsync(
        DecisionRequest request, DecisionOptions? options = null, CancellationToken cancellationToken = default)
    {
        DecisionResponse response = await base.GetDecisionAsync(request, options, cancellationToken);

        int unanswered = response.Answers.Count(a => a is UnansweredDecisionAnswer);
        log.Add($"{response.ModelId}: {request.Questions.Count} questions, {unanswered} unanswered");
        return response;
    }
}
