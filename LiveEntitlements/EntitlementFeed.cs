using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace LiveEntitlements;

public record Entitlement(int Version, string Plan, int MaxSeats);

// Holds the current snapshot and pushes every new one to each open stream.
public sealed class EntitlementFeed
{
    private readonly Lock _gate = new();
    private readonly List<Channel<Entitlement>> _subscribers = [];
    private Entitlement _current = new(1, "Basic", 5);

    public Entitlement Publish(string plan, int maxSeats)
    {
        lock (_gate)
        {
            _current = new Entitlement(_current.Version + 1, plan, maxSeats);
            foreach (var subscriber in _subscribers)
                subscriber.Writer.TryWrite(_current);
            return _current;
        }
    }

    public async IAsyncEnumerable<SseItem<Entitlement>> WatchAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var channel = Channel.CreateUnbounded<Entitlement>();
        lock (_gate)
        {
            _subscribers.Add(channel);
            channel.Writer.TryWrite(_current); // a new client gets the current state first
        }

        try
        {
            await foreach (var snapshot in channel.Reader.ReadAllAsync(cancellationToken))
                yield return new SseItem<Entitlement>(snapshot, "entitlement")
                {
                    EventId = snapshot.Version.ToString(),
                    ReconnectionInterval = TimeSpan.FromSeconds(5)
                };
        }
        finally
        {
            lock (_gate) _subscribers.Remove(channel);
        }
    }
}
