using Microsoft.Extensions.AI;

namespace TicketDecisions;

public static class Triage
{
    // Three questions in one request: a choice, a yes/no and a score.
    public static readonly DecisionDefinition<TicketDecision> Definition =
        DecisionDefinition<TicketDecision>.Create(builder =>
        {
            builder.Choice(result => result.Category);
            builder.BinaryProbability(result => result.RefundProbability,
                "Is the customer asking for a refund?");
            builder.ExpectedScore(result => result.Urgency,
            [
                new("low", "Can wait for normal processing."),
                new("medium", "Should be handled today."),
                new("high", "Needs immediate attention."),
            ]);
        });
}
