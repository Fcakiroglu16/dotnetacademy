NativeReading good = new(42, 215, 0);
NativeReading fault = new(43, 999, 1);
NativeReading* goodAddress = &good;
NativeReading* faultAddress = &fault;

ManagedReading first = unsafe(ReadReading(goodAddress));
ManagedReading second = unsafe(ReadReading(faultAddress));

if (first != new ManagedReading(42, 21.5m) || second != new ManagedReading(43, null))
    throw new InvalidOperationException("The native status or reading was decoded incorrectly.");

Console.WriteLine(FormattableString.Invariant($"Sensor {first.SensorId}: {first.Celsius:0.0} C"));
Console.WriteLine($"Sensor {second.SensorId}: fault");

static unsafe ManagedReading ReadReading(NativeReading* address)
{
    NativeReading snapshot = unsafe(*address);
    return new ManagedReading(snapshot.SensorId,
        snapshot.Status == 0 ? snapshot.TenthsCelsius / 10m : null);
}

public readonly record struct NativeReading(int SensorId, int TenthsCelsius, int Status);
public readonly record struct ManagedReading(int SensorId, decimal? Celsius);
