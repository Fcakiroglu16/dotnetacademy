string[] existingTags = ["Admin", "Editor"];
HashSet<string> tags =
    [with(StringComparer.OrdinalIgnoreCase), .. existingTags, "ADMIN"];

if (tags.Count != 2 || !tags.Contains("editor"))
    throw new InvalidOperationException("The comparer was not applied.");

Console.WriteLine($"Unique tags: {tags.Count}");
