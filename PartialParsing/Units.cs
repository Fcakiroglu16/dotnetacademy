namespace PartialParsing;

// Known units are interned so the span parser does not allocate a string for them.
public static class Units
{
    private static readonly string[] Known = ["C", "%", "hPa", "km/h"];

    public static string Get(ReadOnlySpan<char> unit)
    {
        foreach (string known in Known)
        {
            if (unit.SequenceEqual(known)) return known;
        }

        return unit.ToString();
    }
}
