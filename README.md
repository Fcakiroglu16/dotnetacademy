# C# 15 Closed Hierarchies and Exhaustive Switch Expressions

A shipment has three states, and each state carries its own data. A `closed` base type gives consumers an exhaustive switch over those states.

A closed class is implicitly abstract. Its direct subclasses must be declared in the same assembly, so the compiler can check the switch. The leaf types here are sealed to prevent further derivation. This keeps the shared base type available for ordinary inheritance and pattern matching.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --project src
```

Expected output

```text
Pending | Tracking PKG-42 | Delivered
```

The switch handles Pending, InTransit and Delivered. Add another direct state in this assembly and the compiler can report the missing case. The records also let the InTransit arm extract its tracking ID directly.

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15#closed-hierarchies)
