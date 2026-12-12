# C# 15 Extension Indexers for Types You Do Not Own

A reporting page needs to look up a price by its country code. An extension indexer adds bracket syntax to the receiver without changing its declaration.

An indexer belongs to an instance, so the extension block declares a named receiver. Here, `TryGetValue` gives expected behavior for missing entries, while the nullable return distinguishes a missing price from a zero price. Import the namespace containing the extension when consuming it from another file or project.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --project src
```

Expected output

```text
TR: 250
```

Import the namespace of the extension class from a separate project. This example uses a keyed lookup, so the indexer can delegate directly to the price dictionary.

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15#extension-indexers)
