# .NET 11 File-Based Apps with the Include Directive

A quick console tool can outgrow a single file before it needs a project. The .NET 11 SDK lets a file-based app compile helper source files with `#:include`.

Put the directive in the entry file and give it the path to the helper. Run the entry file directly with `dotnet run --file`. Both sources participate in the same compilation.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --file src/Program.cs
```

Expected output

```text
ORD-0042
```

The included file holds a formatting helper. The entry file stays responsible for running the check. Both paths are relative to the branch root when you run the command below.

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-11/sdk#file-based-apps-split-across-files)
