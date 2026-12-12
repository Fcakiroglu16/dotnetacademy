#!/usr/bin/env dotnet
#:include OrderLabel.cs

string label = OrderLabel.Format(42);
if (label != "ORD-0042")
    throw new InvalidOperationException("Unexpected label.");

Console.WriteLine(label);
