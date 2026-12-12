# C# 15 Static Interface Helpers on Older Targets

A shared library may target an older framework and still want to put a helper beside the contract it serves. C# 15 permits public nonvirtual static interface members even when the target reference assembly lacks default-interface-implementation support.

The caller uses `ITemperature.ToCelsius` directly. Implementing types do not provide the helper. Runtime dispatch for instance default implementations and `static abstract` or `static virtual` members still needs runtime support.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --project src
```

Expected output

```text
Freezing: 0 °C; boiling: 100 °C
```

The sample compiles the contract for .NET Standard 1.6 on purpose to exercise the older reference surface, then calls it from a .NET 11 console app. Choose a supported target for new libraries.

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15#non-virtual-static-interface-members-on-older-runtimes)
