using System.Diagnostics;

// A slow downstream dependency. It takes 800 ms and honours the token it is given.
public sealed class Warehouse
{
    public async Task<int> ReadAsync(string caller, CancellationToken token)
    {
        var clock = Stopwatch.StartNew();
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(800), token);
            Console.WriteLine($"  warehouse [{caller}]: finished after {Round(clock)} ms");
            return 42;
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine($"  warehouse [{caller}]: stopped after {Round(clock)} ms");
            throw;
        }
    }

    private static long Round(Stopwatch clock) => (long)Math.Round(clock.ElapsedMilliseconds / 50.0) * 50;
}
