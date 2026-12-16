using System.Text.Json;
using Microsoft.Extensions.AI;

namespace TicketDecisions;

// A tiny, deterministic IDecisionClient provider. It stands in for a decision model so the
// sample runs offline: it counts keyword hits in the request state and turns them into
// probabilities. A real provider (OpenAI Decisions, a System One server) plugs in the same way.
public sealed class KeywordDecisionClient(IReadOnlyDictionary<string, string[]> rules) : IDecisionClient
{
    public static readonly DecisionUnansweredReason InsufficientInput = new("insufficient_input");

    public Task<DecisionResponse> GetDecisionAsync(
        DecisionRequest request, DecisionOptions? options = null, CancellationToken cancellationToken = default)
    {
        // Fail loudly on input this provider cannot read, instead of silently ignoring it.
        if (request.Contents.Count > 0)
        {
            throw new NotSupportedException("KeywordDecisionClient only reads the request state.");
        }

        string text = ReadText(request.State);

        List<DecisionAnswer> answers = [];
        foreach (DecisionQuestion question in request.Questions)
        {
            answers.Add(string.IsNullOrWhiteSpace(text)
                ? new UnansweredDecisionAnswer(question.Id, question.Kind) { Reason = InsufficientInput }
                : Answer(question, text));
        }

        return Task.FromResult(new DecisionResponse(answers) { ModelId = options?.ModelId ?? "keyword-rules-v1" });
    }

    private DecisionAnswer Answer(DecisionQuestion question, string text) => question switch
    {
        ChoiceDecisionQuestion choice => AnswerChoice(choice, text),
        BinaryDecisionQuestion binary => AnswerBinary(binary, text),
        ScoreDecisionQuestion score => AnswerScore(score, text),
        _ => throw new NotSupportedException($"Question kind {question.Kind} is not supported."),
    };

    private ChoiceDecisionAnswer AnswerChoice(ChoiceDecisionQuestion question, string text)
    {
        DecisionProbability[] probabilities = Normalize(
            question.Candidates.Select(c => (c.Id, Hits(question.Id, c.Id, text))));
        string selected = probabilities.MaxBy(p => p.Value)!.Id;
        return new ChoiceDecisionAnswer(question.Id, selected, probabilities);
    }

    private BinaryDecisionAnswer AnswerBinary(BinaryDecisionQuestion question, string text)
    {
        int hits = Hits(question.Id, "true", text);
        double trueProbability = hits == 0 ? 0.02 : Math.Min(0.98, 0.6 + 0.2 * (hits - 1));
        return new BinaryDecisionAnswer(question.Id, trueProbability);
    }

    private ScoreDecisionAnswer AnswerScore(ScoreDecisionQuestion question, string text)
    {
        DecisionProbability[] probabilities = Normalize(
            question.Levels.Select(l => (l.Id, Hits(question.Id, l.Id, text))));
        int best = Array.IndexOf(probabilities, probabilities.MaxBy(p => p.Value));
        return new ScoreDecisionAnswer(question.Id, best, probabilities);
    }

    private int Hits(string questionId, string optionId, string text) =>
        rules.TryGetValue($"{questionId}:{optionId}", out string[]? keywords)
            ? keywords.Count(k => text.Contains(k, StringComparison.OrdinalIgnoreCase))
            : 0;

    // Add a small prior to every option so no probability is exactly zero, then scale to 1.
    private static DecisionProbability[] Normalize(IEnumerable<(string Id, int Hits)> options)
    {
        var weights = options.Select(o => (o.Id, Weight: o.Hits + 0.1)).ToArray();
        double total = weights.Sum(w => w.Weight);
        return [.. weights.Select(w => new DecisionProbability(w.Id, Math.Round(w.Weight / total, 4)))];
    }

    private static string ReadText(JsonElement? state) =>
        state is { ValueKind: JsonValueKind.Object } obj && obj.TryGetProperty("text", out JsonElement text)
            ? text.GetString() ?? ""
            : state?.ToString() ?? "";

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose() { }
}
