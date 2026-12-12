string[] accountLabels = ["Fulfillment", "Returns"];
string[] webhookLabels = ["FULFILLMENT", "Priority", "AUDIT"];

HashSet<string> labels = BuildRoutingLabels(accountLabels, webhookLabels);
if (labels.Count != 4 || !labels.Contains("AUDIT") || !labels.Contains("Fulfillment"))
    throw new InvalidOperationException("The webhook produced duplicate or missing routes.");

string[] normalized = labels.Select(label => label.ToLowerInvariant())
    .Order(StringComparer.Ordinal).ToArray();
if (!normalized.SequenceEqual(["audit", "fulfillment", "priority", "returns"]))
    throw new InvalidOperationException("The route set did not match the expected labels.");

Console.WriteLine($"Routing labels: {string.Join(", ", normalized)}");

static HashSet<string> BuildRoutingLabels(string[] account, string[] webhook) =>
    [with(StringComparer.OrdinalIgnoreCase), "audit", .. account, .. webhook];
