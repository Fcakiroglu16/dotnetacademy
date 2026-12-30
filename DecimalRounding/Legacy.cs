using System.Globalization;

namespace DecimalRounding;

// Reproduces the pre-.NET 11 results on purpose, for code that must keep old numbers.
public static class Legacy
{
    // Old (decimal)double kept 15 significant digits: round-trip through "G15".
    public static decimal ToDecimal(double value) =>
        decimal.Parse(value.ToString("G15", CultureInfo.InvariantCulture),
                      NumberStyles.Float, CultureInfo.InvariantCulture);

    // Old Math.Round(double, digits) scaled by 10^digits, rounded, then scaled back.
    public static double Round(double value, int digits, MidpointRounding mode)
    {
        double pow10 = Math.Pow(10, digits);
        return Math.Round(value * pow10, mode) / pow10;
    }
}
