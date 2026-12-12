using System.Globalization;
using System.Numerics;

var routine = new InstrumentReading("2.5", "1E-9");
var trace = new InstrumentReading("3E-35", "1E-6");
Decimal128 routineMolar = ToMolar(routine);
Decimal128 traceMolar = ToMolar(trace);

if (routineMolar != Parse("2.5E-9") || traceMolar != Parse("3E-41"))
    throw new InvalidOperationException("Instrument normalization lost a measurement.");

Console.WriteLine($"Routine reading: {routineMolar.ToString("E1", CultureInfo.InvariantCulture)} mol/L");
Console.WriteLine($"Trace reading: {traceMolar.ToString("E0", CultureInfo.InvariantCulture)} mol/L");

static Decimal128 ToMolar(InstrumentReading reading) =>
    Parse(reading.Value) * Parse(reading.MolesPerLiterFactor);

static Decimal128 Parse(string value) => Decimal128.Parse(value, CultureInfo.InvariantCulture);

public sealed record InstrumentReading(string Value, string MolesPerLiterFactor);
