string[][] rows =
[
    ["skip-row", "ignored"],
    ["ready", "stop", "ignored"],
    ["never visited"]
];

List<string> visited = [];
scan: foreach (string[] row in rows)
{
    foreach (string item in row)
    {
        if (item == "skip-row")
            continue scan;

        if (item == "stop")
            break scan;

        visited.Add(item);
    }
}

if (!visited.SequenceEqual(["ready"]))
    throw new InvalidOperationException("The scan took an unexpected path.");

Console.WriteLine(string.Join(", ", visited));
