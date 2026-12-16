using System.Text.Json;
using Microsoft.Extensions.AI;

namespace TicketDecisions.Tests;

public class DecisionTests
{
    private static IDecisionClient KeywordClient() => new KeywordDecisionClient(KeywordRules.Default);

    [Fact]
    public void Definition_turns_each_property_into_one_question()
    {
        var questions = Triage.Definition.Questions;

        Assert.Equal(["category", "refundProbability", "urgency"], questions.Select(q => q.Id));
        Assert.Equal([DecisionKind.Choice, DecisionKind.Binary, DecisionKind.Score], questions.Select(q => q.Kind));

        var category = Assert.IsType<ChoiceDecisionQuestion>(questions[0]);
        Assert.Equal(["Billing", "Technical", "Account"], category.Candidates.Select(c => c.Id));

        var urgency = Assert.IsType<ScoreDecisionQuestion>(questions[2]);
        Assert.Equal(["low", "medium", "high"], urgency.Levels.Select(l => l.Id));
    }

    [Fact]
    public async Task Typed_call_sends_the_ticket_as_json_state_and_fills_the_record()
    {
        var client = new FixedDecisionClient(
            new ChoiceDecisionAnswer("category", "Account",
                [new("Billing", 0.05), new("Technical", 0.15), new("Account", 0.80)]),
            new BinaryDecisionAnswer("refundProbability", 0.25),
            new ScoreDecisionAnswer("urgency", 2, [new("low", 0.1), new("medium", 0.3), new("high", 0.6)]));

        var response = await client.GetDecisionAsync(new SupportTicket("T-1", "hello"), Triage.Definition);

        JsonElement state = client.LastRequest!.State!.Value;
        Assert.Equal("T-1", state.GetProperty("id").GetString());
        Assert.Equal("hello", state.GetProperty("text").GetString());

        Assert.Equal(TicketCategory.Account, response.Result.Category);
        Assert.Equal(0.25, response.Result.RefundProbability);
        // Expected score = 0 * 0.1 + 1 * 0.3 + 2 * 0.6
        Assert.Equal(1.5, response.Result.Urgency, precision: 6);
        Assert.Equal(0.80, response.GetChoiceDistribution(r => r.Category)[TicketCategory.Account]);
    }

    [Fact]
    public async Task Keyword_provider_puts_most_probability_on_the_matching_category()
    {
        var response = await KeywordClient().GetDecisionAsync(
            new SupportTicket("T-1001", "I cannot sign in after resetting my password, and my team is blocked."),
            Triage.Definition);

        var distribution = response.GetChoiceDistribution(r => r.Category);
        Assert.Equal(TicketCategory.Account, response.Result.Category);
        Assert.Equal(1.0, distribution.Values.Sum(), precision: 3);
        Assert.True(distribution[TicketCategory.Account] > 0.9);
        Assert.True(response.Result.RefundProbability < 0.05);
    }

    [Fact]
    public async Task Typed_call_throws_when_any_question_is_unanswered()
    {
        var ex = await Assert.ThrowsAsync<DecisionUnansweredException>(() =>
            KeywordClient().GetDecisionAsync(new SupportTicket("T-1005", "  "), Triage.Definition));

        Assert.Equal(["category", "refundProbability", "urgency"], ex.QuestionIds);
        var unanswered = Assert.IsType<UnansweredDecisionAnswer>(ex.Response.Answers[0]);
        Assert.Equal(KeywordDecisionClient.InsufficientInput, unanswered.Reason);
    }

    [Fact]
    public async Task Untyped_call_keeps_the_answers_that_did_come_back()
    {
        var client = new FixedDecisionClient(
            new ChoiceDecisionAnswer("category", "Billing",
                [new("Billing", 0.9), new("Technical", 0.05), new("Account", 0.05)]),
            new UnansweredDecisionAnswer("refundProbability", DecisionKind.Binary) { Reason = DecisionUnansweredReason.Refusal },
            new ScoreDecisionAnswer("urgency", 0, [new("low", 0.7), new("medium", 0.2), new("high", 0.1)]));

        DecisionResponse response = await client.GetDecisionAsync(
            new SupportTicket("T-9", "invoice"), Triage.Definition.Questions);

        var category = Assert.IsType<ChoiceDecisionAnswer>(response.GetAnswer("category"));
        Assert.Equal("Billing", category.SelectedCandidateId);
        Assert.Equal(["refundProbability"],
            response.Answers.OfType<UnansweredDecisionAnswer>().Select(a => a.QuestionId));
    }

    [Theory]
    [InlineData("I cannot sign in after resetting my password, and my team is blocked.", "account-urgent")]
    [InlineData("I was charged twice for my annual plan. I want my money back.", "refund-desk")]
    [InlineData("The export button fails with error 503 and my report is due within the hour.", "technical-urgent")]
    [InlineData("The app shows an error when I open settings, please look at it soon.", "technical")]
    [InlineData("Your product is hard to use and I have a question about my profile and my invoice.", "human-review")]
    [InlineData("   ", "human-review")]
    public async Task Router_turns_probabilities_into_a_queue(string text, string expectedQueue)
    {
        Route route = await new TicketRouter(KeywordClient()).RouteAsync(new SupportTicket("T", text));

        Assert.Equal(expectedQueue, route.Queue);
    }

    [Fact]
    public async Task Router_sends_low_confidence_answers_to_a_person()
    {
        var client = new FixedDecisionClient(
            new ChoiceDecisionAnswer("category", "Technical",
                [new("Billing", 0.30), new("Technical", 0.45), new("Account", 0.25)]),
            new BinaryDecisionAnswer("refundProbability", 0.0),
            new ScoreDecisionAnswer("urgency", 0, [new("low", 1.0), new("medium", 0.0), new("high", 0.0)]));

        Route route = await new TicketRouter(client).RouteAsync(new SupportTicket("T", "anything"));

        Assert.Equal("human-review", route.Queue);
    }

    [Fact]
    public async Task Middleware_sees_every_call_in_the_pipeline()
    {
        List<string> audit = [];
        using IDecisionClient client = KeywordClient()
            .AsBuilder()
            .Use(inner => new AuditingDecisionClient(inner, audit))
            .Build();

        await client.GetDecisionAsync(new SupportTicket("A", "invoice"), Triage.Definition);
        await new TicketRouter(client).RouteAsync(new SupportTicket("B", " "));

        Assert.Equal(
            ["keyword-rules-v1: 3 questions, 0 unanswered", "keyword-rules-v1: 3 questions, 3 unanswered"],
            audit);
    }

    [Fact]
    public async Task AsAIFunction_exposes_the_decision_as_a_tool()
    {
        AIFunction tool = Triage.Definition.AsAIFunction<SupportTicket>(KeywordClient(), new() { Name = "TriageTicket" });

        object? result = await tool.InvokeAsync(new AIFunctionArguments
        {
            ["state"] = new SupportTicket("T-1003", "The export button fails with error 503."),
        });

        Assert.Equal("TriageTicket", tool.Name);
        Assert.Contains("state", tool.JsonSchema.GetRawText());
        var json = Assert.IsType<JsonElement>(result);
        Assert.Equal("Technical", json.GetProperty("category").GetString());
    }

    [Fact]
    public async Task Provider_fails_loudly_on_content_it_cannot_read()
    {
        await Assert.ThrowsAsync<NotSupportedException>(() =>
            KeywordClient().GetDecisionAsync(
                "Please look at this.", Triage.Definition,
                contents: [new DataContent(new byte[] { 1, 2, 3 }, "image/png")]));
    }
}
