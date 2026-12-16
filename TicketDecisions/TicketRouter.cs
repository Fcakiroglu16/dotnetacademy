using Microsoft.Extensions.AI;

namespace TicketDecisions;

public sealed record Route(string Queue, string Reason);

// Turns probabilities into an action. The thresholds are explicit numbers you can test and tune.
public sealed class TicketRouter(IDecisionClient decisions)
{
    public const double MinCategoryConfidence = 0.60;
    public const double RefundReviewThreshold = 0.10;
    public const double UrgentScore = 1.50; // 0 = low, 1 = medium, 2 = high

    public async Task<Route> RouteAsync(SupportTicket ticket, CancellationToken cancellationToken = default)
    {
        DecisionResponse<TicketDecision> response;
        try
        {
            response = await decisions.GetDecisionAsync(ticket, Triage.Definition, cancellationToken: cancellationToken);
        }
        catch (DecisionUnansweredException ex)
        {
            // The typed API is all-or-nothing: a missing answer never looks like a real one.
            return new Route("human-review", $"unanswered: {string.Join(", ", ex.QuestionIds)}");
        }

        TicketDecision decision = response.Result;
        var (category, confidence) = response.GetChoiceDistribution(r => r.Category).MaxBy(p => p.Value);

        if (confidence < MinCategoryConfidence)
        {
            return new Route("human-review", $"category unclear: {category} at {confidence:P0}");
        }

        if (decision.RefundProbability >= RefundReviewThreshold)
        {
            return new Route("refund-desk", $"refund probability {decision.RefundProbability:P0}");
        }

        string queue = category.ToString().ToLowerInvariant();
        return decision.Urgency >= UrgentScore
            ? new Route($"{queue}-urgent", $"expected urgency {decision.Urgency:F2}")
            : new Route(queue, $"{category} at {confidence:P0}, urgency {decision.Urgency:F2}");
    }
}
