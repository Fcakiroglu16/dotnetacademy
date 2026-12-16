using System.ComponentModel;

namespace TicketDecisions;

// The input the decision model reads. It is serialized to JSON as the request's state.
public sealed record SupportTicket(string Id, string Text);

// One property per question. DecisionDefinition<T> fills it in from the answers.
public sealed record TicketDecision(
    [property: Description("Classify the customer's main concern.")] TicketCategory Category,
    double RefundProbability,
    double Urgency);

public enum TicketCategory
{
    [Description("Payment, invoice, or charge concerns.")] Billing,
    [Description("Product defects, errors, or outages.")] Technical,
    [Description("Sign-in, profile, or account access.")] Account,
}
