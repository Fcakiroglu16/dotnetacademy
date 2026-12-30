using System.Globalization;
using DecimalRounding;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
Console.WriteLine($"Runtime: .NET {Environment.Version}");

// Values come from an array so the compiler cannot fold the casts at build time.
double[] stored = [1.23, 0.1, 1.1];

Console.WriteLine();
Console.WriteLine("1) (decimal)double");
foreach (double d in stored)
{
    decimal converted = (decimal)d;
    decimal literal = decimal.Parse(d.ToString("R"));   // what the source text meant
    Console.WriteLine($"   {d,-5} -> {converted,-32} equals literal: {converted == literal}");
}

decimal fromDb = (decimal)stored[2];                     // 1.1 read from a REAL column
Console.WriteLine($"   1.1 % 0.1m == 0 ? {fromDb % 0.1m == 0m}");

Console.WriteLine();
Console.WriteLine("2) Math.Round(double, 2)");
double[] prices = [655.925, 2.675];
foreach (double p in prices)
{
    Console.WriteLine($"   {p} is stored as {p:F20}");
    Console.WriteLine($"     AwayFromZero -> {Math.Round(p, 2, MidpointRounding.AwayFromZero)}");
}

Console.WriteLine();
Console.WriteLine("3) Fixes");
decimal price = 655.925m;                                // decimal from the start
Console.WriteLine($"   decimal literal  : Math.Round(655.925m, 2) = {Math.Round(price, 2, MidpointRounding.AwayFromZero)}");
Console.WriteLine($"   legacy conversion: {Legacy.ToDecimal(stored[0])}");
Console.WriteLine($"   legacy rounding  : {Legacy.Round(prices[0], 2, MidpointRounding.AwayFromZero)}");
