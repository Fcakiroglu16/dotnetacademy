using System.Text.RegularExpressions;

const string log = "INFO start\r\nWARN retry\u2028WARN slow\nWARN done";
var pattern = new Regex("^WARN .+$", RegexOptions.Multiline | RegexOptions.AnyNewLine);
string[] lines = pattern.Matches(log).Select(match => match.Value).ToArray();

if (!lines.SequenceEqual(["WARN retry", "WARN slow", "WARN done"]))
    throw new InvalidOperationException("Unexpected line matches.");

Console.WriteLine(string.Join(" | ", lines));
