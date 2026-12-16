# IDecisionClient in .NET: Probability-Scored Ticket Triage You Can Unit Test

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[IDecisionClient in .NET: Probability-Scored Ticket Triage You Can Unit Test](https://dotnetacademy.dev/lesson/idecisionclient-in-net-probability-scored-ticket-triage-you-can-unit-test/491).

```csharp
var definition = DecisionDefinition<TicketDecision>.Create(builder =>
{
    builder.Choice(result => result.Category);
    builder.BinaryProbability(result => result.RefundProbability, "Is the customer asking for a refund?");
    builder.ExpectedScore(result => result.Urgency, [new("low", "..."), new("medium", "..."), new("high", "...")]);
});

DecisionResponse<TicketDecision> response = await client.GetDecisionAsync(ticket, definition);
var distribution = response.GetChoiceDistribution(r => r.Category);
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- `Microsoft.Extensions.AI` 11.1.0 (experimental decision APIs, `MEAI001` suppressed)
- No model, key or network: the sample ships a small keyword-based `IDecisionClient` provider so it runs offline

## Projects

| Project | What it shows |
| --- | --- |
| `TicketDecisions` | `DecisionDefinition<T>` with choice, binary and score questions, a custom `IDecisionClient` provider, threshold routing, `DelegatingDecisionClient` middleware and `AsAIFunction` |
| `TicketDecisions.Tests` | 15 xUnit tests: generated questions, JSON state, expected scores, unanswered questions, routing thresholds, middleware and the tool |

## Run

```bash
dotnet run --project TicketDecisions
dotnet test
```
