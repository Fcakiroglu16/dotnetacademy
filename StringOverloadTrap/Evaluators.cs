using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;

namespace StringOverloadTrap;

// Version 1: one method that takes a JSON value.
public static class EvaluatorV1
{
    public static string Evaluate(JsonNode? node) => Describe(node);

    internal static string Describe(JsonNode? node)
        => node is null ? "JsonNode: null" : $"JsonNode: {node.GetValueKind()} {node.ToJsonString()}";
}

// Version 2: a string overload added later for callers that have JSON text.
public static class EvaluatorV2
{
    public static string Evaluate(JsonNode? node) => EvaluatorV1.Describe(node);

    public static string Evaluate(string json) => "parsed text, " + EvaluatorV1.Describe(JsonNode.Parse(json));
}

// Version 3: an attempted fix with OverloadResolutionPriority.
public static class EvaluatorV3
{
    public static string Evaluate(JsonNode? node) => EvaluatorV1.Describe(node);

    [OverloadResolutionPriority(-1)]
    public static string Evaluate(string json) => "parsed text, " + EvaluatorV1.Describe(JsonNode.Parse(json));
}

// Version 4: the real fix. JSON text gets its own method name.
public static class EvaluatorV4
{
    public static string Evaluate(JsonNode? node) => EvaluatorV1.Describe(node);

    public static string EvaluateJson(string json) => "parsed text, " + EvaluatorV1.Describe(JsonNode.Parse(json));
}
