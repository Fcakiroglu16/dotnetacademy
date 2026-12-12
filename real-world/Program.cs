using System.Text.RegularExpressions;

const string bundle = "ERROR [INC-104] inventory timeout\r\n" +
    "INFO [INC-115] recovered\u2029" +
    "ERROR [INC-209] carrier unavailable\n" +
    "ERROR [INC-310] invoice stalled";

var incidents = new Regex(
    @"^ERROR \[(?<id>INC-[0-9]+)\] (?<message>.+)$",
    RegexOptions.Multiline | RegexOptions.AnyNewLine | RegexOptions.CultureInvariant,
    TimeSpan.FromSeconds(1));

string[] report = incidents.Matches(bundle)
    .Select(match => $"{match.Groups["id"].Value}: {match.Groups["message"].Value}")
    .ToArray();

if (!report.SequenceEqual(["INC-104: inventory timeout", "INC-209: carrier unavailable",
        "INC-310: invoice stalled"]))
    throw new InvalidOperationException("Incident export was parsed incorrectly.");

foreach (string row in report)
    Console.WriteLine(row);
