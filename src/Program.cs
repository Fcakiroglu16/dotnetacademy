ShipmentState[] states = [new Pending(), new InTransit("PKG-42"), new Delivered()];
string[] actual = states.Select(Describe).ToArray();

if (!actual.SequenceEqual(["Pending", "Tracking PKG-42", "Delivered"]))
    throw new InvalidOperationException("Unexpected shipment status.");

Console.WriteLine(string.Join(" | ", actual));

static string Describe(ShipmentState state) => state switch
{
    Pending => "Pending",
    InTransit(var trackingId) => $"Tracking {trackingId}",
    Delivered => "Delivered"
};

public closed record class ShipmentState;
public sealed record Pending : ShipmentState;
public sealed record InTransit(string TrackingId) : ShipmentState;
public sealed record Delivered : ShipmentState;
