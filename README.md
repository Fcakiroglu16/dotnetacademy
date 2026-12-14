# The PDB Path Inside Your Release DLL: Read the PE Debug Directory and Hide It

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[The PDB Path Inside Your Release DLL: Read the PE Debug Directory and Hide It](https://dotnetacademy.dev/lesson/the-pdb-path-inside-your-release-dll-read-the-pe-debug-directory-and-hide-it/488).

```csharp
using var pe = new PEReader(stream);
foreach (var entry in pe.ReadDebugDirectory())
    if (entry.Type == DebugDirectoryEntryType.CodeView)
        Console.WriteLine(pe.ReadCodeViewDebugDirectoryData(entry).Path);
```

```xml
<PathMap>$(MSBuildProjectDirectory)=/src/</PathMap>
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- A git clone of this repository (the `ContinuousIntegrationBuild` variant maps paths relative to the repository root)

## Projects

| Project | What it shows |
| --- | --- |
| `PeDebugDirectory` | `DebugDirectoryReport` reads a DLL's debug directory with `PEReader`; the console compares five builds and their stack frames |
| `Variants/Variant.*` | One tiny library built five ways: default, `PathMap`, `ContinuousIntegrationBuild`, `DebugType=embedded`, `DebugType=none` |
| `PeDebugDirectory.Tests` | Six xUnit tests: absolute path by default, DLL/PDB GUID match, and the effect of each setting |

## Run

```bash
dotnet run --project PeDebugDirectory -c Release
dotnet test
```
