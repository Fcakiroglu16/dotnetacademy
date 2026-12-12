#!/usr/bin/env dotnet
#:include PickList.cs
#:include OrderFixture.cs

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: dotnet run --file real-world/Program.cs -- ORDER-ID");
    return 2;
}

if (args is ["--verify"])
{
    string[] picks = PickList.ForOrder("ORD-42", OrderFixture.Lines);
    if (!picks.SequenceEqual(["Bin A-03: 2 × CH-01", "Bin B-01: 1 × CH-02"]) ||
        PickList.ForOrder("ORD-404", OrderFixture.Lines).Length != 0)
        throw new InvalidOperationException("Unexpected generated pick list.");
    Console.WriteLine("Pick-list checks passed.");
    return 0;
}

string[] report = PickList.ForOrder(args[0], OrderFixture.Lines);
if (report.Length == 0)
{
    Console.Error.WriteLine($"No pickable lines for {args[0]}.");
    return 3;
}

foreach (string pick in report)
    Console.WriteLine(pick);
return 0;
