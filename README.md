# .NET 11 Decimal128 and IEEE 754 Decimal Floating Point

Decimal floating point is useful when an exchange format needs decimal values with a large exponent range. .NET 11 adds `Decimal32`, `Decimal64`, and `Decimal128` in `System.Numerics`.

Parse decimal text with `InvariantCulture` when the data format uses a dot. This sample checks an exact base-10 sum and verifies an exponent beyond the range of `decimal`. Decimal floating point still rounds when a result exceeds its format's precision.

## Run the example

Use the .NET 11 SDK. Tested with `11.0.100`. Run from the branch root.

```bash
dotnet run --project src
```

Expected output

```text
Decimal128 sum and exponent checks passed.
```

The three types provide different precision and exponent ranges. Pick a format based on the values you exchange and the rounding rules you need. The two assertions exercise decimal addition and a wide exponent separately.

[Microsoft Learn release notes](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-11/libraries#ieee-754-decimal-floating-point-types)
