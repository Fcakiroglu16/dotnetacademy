# .NET 11 Regex AnyNewLine for Mixed Line Endings

Logs copied from multiple systems can mix CRLF, LF, and Unicode line separators. `RegexOptions.AnyNewLine` lets the regular expression engine recognize these line endings consistently.

`Multiline` makes the anchors work per line. `AnyNewLine` extends which characters count as line endings for the anchors and for `.`. The example verifies three matches from a string containing CRLF, a Unicode line separator, and LF.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --project src
```

Expected output

```text
WARN retry | WARN slow | WARN done
```

The input uses three different line endings, and the resulting matches contain none of the separators. This is useful when a single log export combines text from several sources.

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-11/libraries#regular-expressions)
