Console.WriteLine("1. Pattern-based disposal: a ref struct with a public Dispose()");
using (var buffer = new PooledBuffer(100))
{
    buffer.Span.Fill(7);
    Console.WriteLine($"  sum of the span = {Sum(buffer.Span)}");
}

Console.WriteLine("2. using var: Dispose runs before the exception leaves the method");
try
{
    ParseHeader();
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"  caught: {ex.Message}");
}

Console.WriteLine("3. Generic code: IDisposable plus 'allows ref struct'");
Process(new Lease("orders"));

static int Sum(ReadOnlySpan<byte> bytes)
{
    var total = 0;
    foreach (var b in bytes) total += b;
    return total;
}

static void ParseHeader()
{
    using var buffer = new PooledBuffer(16);
    throw new InvalidOperationException("header was truncated");
}

static void Process<T>(T resource) where T : IDisposable, allows ref struct
{
    using (resource)
    {
        Console.WriteLine($"  working with {typeof(T).Name}, IsByRefLike = {typeof(T).IsByRefLike}");
    }
}
