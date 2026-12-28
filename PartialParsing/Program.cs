using System.Globalization;
using System.Text;
using PartialParsing;

var inv = CultureInfo.InvariantCulture;

// 1. One call: the number and how many characters it used.
bool ok = double.TryParsePartial("21.5C", NumberStyles.Float, inv,
    out double celsius, out int consumed);
Console.WriteLine($"1. ok={ok}, value={celsius.ToString(inv)}, consumed={consumed}, rest=\"{"21.5C"[consumed..]}\"");

// 2. Walk a whole line of readings without cutting substrings.
const string line = "21.5C,40%,1013hPa,-3.25C,12.5km/h";
var readings = new List<Reading>();
ReadingParser.Parse(line, readings);
foreach (Reading r in readings)
{
    Console.WriteLine($"2. {r.Value.ToString(inv),8} {r.Unit}");
}

// 3. UTF-8 bytes work too: parse straight from a network buffer.
ReadOnlySpan<byte> payload = "512MB free"u8;
int.TryParsePartial(payload, NumberStyles.Integer, inv, out int megabytes, out int used);
Console.WriteLine($"3. {megabytes} parsed from bytes, unit=\"{Encoding.UTF8.GetString(payload[used..])}\"");

// 4. NumberStyles decides what "part of the number" means.
double.TryParsePartial("12,7,9", NumberStyles.Number, inv, out double withThousands, out int c1);
double.TryParsePartial("12,7,9", NumberStyles.Float, inv, out double floatOnly, out int c2);
Console.WriteLine($"4. Number: {withThousands.ToString(inv)} (consumed {c1}) | Float: {floatOnly.ToString(inv)} (consumed {c2})");

// 5. Allocations for 100,000 lines: Split + Substring vs one span walk.
Console.WriteLine($"5. Split + Parse  : {Measure(r => ReadingParser.ParseWithSplit(line, r)):N0} bytes");
Console.WriteLine($"5. TryParsePartial: {Measure(r => ReadingParser.Parse(line, r)):N0} bytes");

static long Measure(Action<List<Reading>> parse)
{
    var readings = new List<Reading>(capacity: 8);
    parse(readings); // warm up
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 100_000; i++)
    {
        readings.Clear();
        parse(readings);
    }
    return GC.GetAllocatedBytesForCurrentThread() - before;
}
