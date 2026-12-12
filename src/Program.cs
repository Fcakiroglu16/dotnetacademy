using System.Globalization;
using System.Numerics;

var format = CultureInfo.InvariantCulture;
Decimal128 first = Decimal128.Parse("0.1", format);
Decimal128 second = Decimal128.Parse("0.2", format);
Decimal128 sum = first + second;
Decimal128 large = Decimal128.Parse("1E+100", format);

if (sum != Decimal128.Parse("0.3", format) ||
    large / Decimal128.Parse("1E+99", format) != Decimal128.Parse("10", format))
{
    throw new InvalidOperationException("Unexpected decimal floating-point result.");
}

Console.WriteLine("Decimal128 sum and exponent checks passed.");
