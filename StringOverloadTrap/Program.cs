using System.Text.Json;
using System.Text.Json.Nodes;
using StringOverloadTrap;

string jsonText = "42";

Console.WriteLine("V1: Evaluate(JsonNode?) only");
Show("Evaluate(\"42\")", () => EvaluatorV1.Evaluate("42"));
Show("Evaluate(\"Ana\")", () => EvaluatorV1.Evaluate("Ana"));
Show("Evaluate(null)", () => EvaluatorV1.Evaluate(null));

Console.WriteLine("V2: + Evaluate(string json)");
Show("Evaluate(\"42\")", () => EvaluatorV2.Evaluate("42"));
Show("Evaluate(\"Ana\")", () => EvaluatorV2.Evaluate("Ana"));
Show("Evaluate(null)", () => EvaluatorV2.Evaluate(null));
Show("Evaluate((JsonNode)\"Ana\")", () => EvaluatorV2.Evaluate((JsonNode)"Ana"));

Console.WriteLine("V3: string overload with OverloadResolutionPriority(-1)");
Show("Evaluate(\"42\")", () => EvaluatorV3.Evaluate("42"));
Show("Evaluate(jsonText)", () => EvaluatorV3.Evaluate(jsonText));

Console.WriteLine("V4: EvaluateJson(string json) instead of an overload");
Show("Evaluate(\"42\")", () => EvaluatorV4.Evaluate("42"));
Show("Evaluate(null)", () => EvaluatorV4.Evaluate(null));
Show("EvaluateJson(jsonText)", () => EvaluatorV4.EvaluateJson(jsonText));

static void Show(string call, Func<string> run)
{
    string result;
    try { result = run(); }
    catch (JsonException) { result = "throws JsonException"; }
    catch (Exception ex) { result = $"throws {ex.GetType().Name}"; }
    Console.WriteLine($"  {call,-26} -> {result}");
}
