using System.Text;
using System.Text.Json;

using var stream = new MemoryStream();
await JsonSerializer.SerializeAsyncEnumerable(stream, ReadEvents(), topLevelValues: true);

string jsonLines = Encoding.UTF8.GetString(stream.ToArray());
if (jsonLines != "{\"Id\":101}\n{\"Id\":102}\n")
    throw new InvalidOperationException("Unexpected JSON Lines payload.");

stream.Position = 0;
List<int> ids = [];
await foreach (Event? item in JsonSerializer.DeserializeAsyncEnumerable<Event>(
    stream, topLevelValues: true))
{
    ids.Add(item!.Id);
}

if (!ids.SequenceEqual([101, 102]))
    throw new InvalidOperationException("Unexpected events.");

Console.Write(jsonLines);

static async IAsyncEnumerable<Event> ReadEvents()
{
    yield return new Event(101);
    await Task.Yield();
    yield return new Event(102);
}

public sealed record Event(int Id);
