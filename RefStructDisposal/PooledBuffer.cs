using System.Buffers;

// A stack-only view over a pooled array. No IDisposable: `using` finds Dispose() by pattern.
public ref struct PooledBuffer
{
    private byte[]? _rented;

    public PooledBuffer(int length)
    {
        _rented = ArrayPool<byte>.Shared.Rent(length);
        Span = _rented.AsSpan(0, length);
        Console.WriteLine($"  rented {_rented.Length} bytes for {length}");
    }

    public Span<byte> Span { get; }

    public void Dispose()
    {
        if (_rented is null) return;
        ArrayPool<byte>.Shared.Return(_rented);
        _rented = null;
        Console.WriteLine("  returned the array to the pool");
    }
}
