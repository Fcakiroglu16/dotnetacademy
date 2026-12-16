namespace TicketDecisions;

// Keys are "<question id>:<option id>". The question ids come from the JSON names of the
// TicketDecision properties; the option ids come from the enum members and score levels.
public static class KeywordRules
{
    public static readonly IReadOnlyDictionary<string, string[]> Default = new Dictionary<string, string[]>
    {
        ["category:Billing"] = ["charged", "invoice", "payment", "refund", "card"],
        ["category:Technical"] = ["error", "crash", "broken", "fails", "503", "bug"],
        ["category:Account"] = ["sign in", "password", "login", "locked", "profile"],
        ["refundProbability:true"] = ["refund", "money back", "charged twice"],
        ["urgency:low"] = ["when you can", "no rush", "question"],
        ["urgency:medium"] = ["today", "soon"],
        ["urgency:high"] = ["blocked", "within the hour", "urgent", "production"],
    };
}
