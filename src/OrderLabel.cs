using System.Globalization;

public static class OrderLabel
{
    public static string Format(int id) => "ORD-" + id.ToString("D4", CultureInfo.InvariantCulture);
}
