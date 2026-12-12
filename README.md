# C# 15 Collection Expressions with Constructor Arguments

A set of allowed tags should recognize Admin and ADMIN as the same tag. C# 15 lets the collection expression choose that behavior as it creates the set.

The first element, `with(...)`, supplies arguments to the target collection constructor. The remaining elements populate the set. The spread `.. existingTags` adds an existing sequence, using the same comparer as the inline elements.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --project src
```

Expected output

```text
Unique tags: 2
```

The target type still determines which constructor or builder overload is available. Here, the destination is a `HashSet<string>`, so every item in the spread and the inline item use the same comparer.

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15#collection-expression-arguments)
