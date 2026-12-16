using System.Globalization;
using Microsoft.Extensions.AI;
using TicketDecisions;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

List<string> audit = [];

// Provider + middleware, composed like an IChatClient pipeline.
using IDecisionClient client = new KeywordDecisionClient(KeywordRules.Default)
    .AsBuilder()
    .Use(inner => new AuditingDecisionClient(inner, audit))
    .Build();

SupportTicket[] tickets =
[
    new("T-1001", "I cannot sign in after resetting my password, and my team is blocked."),
    new("T-1002", "I was charged twice for my annual plan. I want my money back."),
    new("T-1003", "The export button fails with error 503 and my report is due within the hour."),
    new("T-1004", "Your product is hard to use and I have a question about my profile and my invoice."),
    new("T-1005", "   "),
];

var router = new TicketRouter(client);

Console.WriteLine("== Typed decision for T-1001");
DecisionResponse<TicketDecision> first = await client.GetDecisionAsync(tickets[0], Triage.Definition);
Console.WriteLine($"Category: {first.Result.Category}");
foreach (var (category, probability) in first.GetChoiceDistribution(r => r.Category))
{
    Console.WriteLine($"  {category,-10} {probability:P1}");
}
Console.WriteLine($"Refund probability: {first.Result.RefundProbability:P1}");
Console.WriteLine($"Expected urgency (0=low, 2=high): {first.Result.Urgency:F2}");

Console.WriteLine();
Console.WriteLine("== Routing");
foreach (SupportTicket ticket in tickets)
{
    Route route = await router.RouteAsync(ticket);
    Console.WriteLine($"{ticket.Id} -> {route.Queue,-16} ({route.Reason})");
}

Console.WriteLine();
Console.WriteLine("== The same decision as a tool");
AIFunction triage = Triage.Definition.AsAIFunction<SupportTicket>(client, new() { Name = "TriageTicket" });
Console.WriteLine($"Tool: {triage.Name}");
object? toolResult = await triage.InvokeAsync(new AIFunctionArguments { ["state"] = tickets[2] });
Console.WriteLine($"Result: {toolResult}");

Console.WriteLine();
Console.WriteLine("== Audit log");
audit.ForEach(Console.WriteLine);
