using System.Text;
using System.Text.Json;

using var stream = new MemoryStream();
await ExportAsync(stream);

string payload = Encoding.UTF8.GetString(stream.ToArray());
string[] records = payload.Split('\n');
if (records.Length != 4 || records[^1] != "" ||
    !records[0].Contains("\"eventId\":\"A-101\"", StringComparison.Ordinal))
    throw new InvalidOperationException("The export did not write the expected JSON Lines framing.");

stream.Position = 0;
var seen = new HashSet<string>(StringComparer.Ordinal);
var replayed = new List<string>();
await foreach (StockEvent? entry in JsonSerializer.DeserializeAsyncEnumerable<StockEvent>(
    stream, topLevelValues: true, options: JsonSerializerOptions.Web))
{
    if (entry is null)
        throw new InvalidOperationException("An inventory event cannot be null.");
    if (seen.Add(entry.EventId))
        replayed.Add($"{entry.EventId} {entry.Action}");
}

if (!replayed.SequenceEqual(["A-101 adjustment", "A-102 transfer"]))
    throw new InvalidOperationException("Replay lost an event or processed a duplicate.");

Console.WriteLine($"Written JSONL records: {records.Length - 1}");
Console.WriteLine($"Replay: {string.Join(", ", replayed)}");

static Task ExportAsync(Stream destination) =>
    JsonSerializer.SerializeAsyncEnumerable(destination, ReadInventoryEvents(),
        topLevelValues: true, options: JsonSerializerOptions.Web);

static async IAsyncEnumerable<StockEvent> ReadInventoryEvents()
{
    yield return new("A-101", "adjustment", "CH-01");
    await Task.Yield();
    yield return new("A-102", "transfer", "CH-02");
    yield return new("A-101", "adjustment", "CH-01");
}

public sealed record StockEvent(string EventId, string Action, string Sku);
