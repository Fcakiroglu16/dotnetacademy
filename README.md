# .NET 11 TryParsePartial: Parse Numbers Without Substrings

![cover](cover.png)

Lesson: [.NET 11 TryParsePartial: Parse Numbers Without Substrings](https://dotnetacademy.dev/lesson/net-11-tryparsepartial-parse-numbers-without-substrings/594)

.NET 11 adds `TryParsePartial` to the numeric types. It parses the number at the start of the input, stops at the first character that does not belong to it, and tells you how many characters it consumed. A line such as `21.5C,40%,1013hPa` can then be read by walking one span, with no `Split` and no `Substring`.

```csharp
if (!double.TryParsePartial(line, NumberStyles.Float,
        CultureInfo.InvariantCulture, out double value, out int consumed))
{
    throw new FormatException($"No number at '{line}'");
}

line = line[consumed..];                 // skip the number
```

## Requirements

- .NET 11 SDK (`11.0.100` or later, see `global.json`)
- No NuGet packages

## Projects

| Project | What it shows |
| --- | --- |
| `PartialParsing` | Console app: `TryParsePartial` on `string`, `ReadOnlySpan<char>` and UTF-8 bytes, a span-walking reading parser, the effect of `NumberStyles`, and an allocation comparison with `Split` + `Parse` |

## Run

```bash
dotnet run --project PartialParsing
```
