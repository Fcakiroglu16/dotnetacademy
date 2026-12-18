using System.Text.Json.Nodes;

static class DocumentReport
{
    public static void Print(string name, JsonNode doc)
    {
        Console.WriteLine();
        Console.WriteLine($"== /openapi/{name}.json: openapi {doc["openapi"]}");

        var search = doc["paths"]!["/books/search"]!.AsObject();
        Console.WriteLine($"/books/search keys: {string.Join(", ", search.Select(p => p.Key))}");

        var sse = doc["paths"]!["/books/stream"]!["get"]!["responses"]!["200"]!
            ["content"]!["text/event-stream"]!.AsObject();
        var item = sse.First();
        Console.WriteLine($"text/event-stream: {item.Key} -> data {item.Value!["properties"]!["data"]!["$ref"]}");

        var legacy = doc["paths"]!["/books/legacy/{id}"]!["get"]!;
        Console.WriteLine($"/books/legacy/{{id}} deprecated: {legacy["deprecated"]}");
    }
}
