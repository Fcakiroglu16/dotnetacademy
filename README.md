# .NET 11 Decimal Conversion and Math.Round: Same Code, Different Numbers

![cover](cover.png)

Lesson: [.NET 11 Decimal Conversion and Math.Round: Same Code, Different Numbers](https://dotnetacademy.dev/lesson/net-11-decimal-conversion-and-mathround-same-code-different-numbers/604)

.NET 11 makes `(decimal)double` and `Math.Round(double, digits)` work on the exact binary value that a `double` holds. `(decimal)1.23` is now `1.2299999999999999822364316060`, and `Math.Round(655.925, 2, MidpointRounding.AwayFromZero)` is now `655.92`. There is no compiler error and no warning: only the numbers change.

```csharp
double[] stored = [1.23, 0.1, 1.1];
decimal converted = (decimal)stored[0];   // .NET 10: 1.23   .NET 11: 1.2299999999999999822364316060

double p = 655.925;                       // stored as 655.92499999999995452526
Math.Round(p, 2, MidpointRounding.AwayFromZero); // .NET 10: 655.93   .NET 11: 655.92
```

## Requirements

- .NET 11 SDK (`11.0.100` or later, see `global.json`)
- .NET 10 runtime, only to run the comparison target
- No NuGet packages

## Projects

| Project | What it shows |
| --- | --- |
| `DecimalRounding` | Console app targeting `net11.0` and `net10.0`: `double` to `decimal` conversions, a `%` check on a value read as `double`, `Math.Round` at a midpoint, and the fixes (decimal from the start, or explicit legacy helpers) |

## Run

```bash
dotnet run --project DecimalRounding -f net11.0
dotnet run --project DecimalRounding -f net10.0
```
