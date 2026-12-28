using System.Globalization;

namespace PartialParsing;

public static class ReadingParser
{
    // Parses "21.5C,40%,1013hPa" by walking one span: no Split, no Substring.
    public static void Parse(ReadOnlySpan<char> line, List<Reading> readings)
    {
        while (!line.IsEmpty)
        {
            if (!double.TryParsePartial(line, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out double value, out int consumed))
            {
                throw new FormatException($"No number at '{line}'");
            }

            line = line[consumed..];                 // skip the number

            int end = line.IndexOf(',');
            if (end < 0) end = line.Length;

            readings.Add(new Reading(value, Units.Get(line[..end])));

            line = end < line.Length ? line[(end + 1)..] : [];
        }
    }

    // The classic way: one string per field, then one per number.
    public static void ParseWithSplit(string line, List<Reading> readings)
    {
        foreach (string field in line.Split(','))
        {
            int unitStart = field.AsSpan().IndexOfAnyExcept("0123456789.-+eE");
            string number = field[..unitStart];
            string unit = field[unitStart..];
            readings.Add(new Reading(
                double.Parse(number, CultureInfo.InvariantCulture), unit));
        }
    }
}
