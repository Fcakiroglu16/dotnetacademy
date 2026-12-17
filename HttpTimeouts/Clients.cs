using System.Diagnostics;
using Microsoft.Extensions.Http.Resilience;

namespace HttpTimeouts;

public static class Clients
{
    // The one transport timeout .NET has an API for, but leaves infinite by default.
    public static SocketsHttpHandler TunedHandler(TimeSpan connectTimeout) => new()
    {
        ConnectTimeout = connectTimeout,
        PooledConnectionLifetime = TimeSpan.FromMinutes(2)
    };

    // Behaves like a host that never answers the TCP handshake
    // (a firewall that silently drops packets, a dead IP in a pool).
    public static SocketsHttpHandler BlackHoleHandler(TimeSpan connectTimeout) => new()
    {
        ConnectTimeout = connectTimeout,
        ConnectCallback = async (context, cancellationToken) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            throw new UnreachableException();
        }
    };

    // An IHttpClientFactory client with the standard resilience pipeline.
    // reapplyTimeout: set HttpClient.Timeout again after AddStandardResilienceHandler.
    public static ResilientClient Resilient(
        Uri baseAddress,
        TimeSpan clientTimeout,
        Action<HttpStandardResilienceOptions> configure,
        bool reapplyTimeout = false)
    {
        var services = new ServiceCollection();

        var builder = services.AddHttpClient("upstream", client =>
        {
            client.BaseAddress = baseAddress;
            client.Timeout = clientTimeout;
        });

        builder.AddStandardResilienceHandler(configure);

        if (reapplyTimeout)
        {
            // Runs after the resilience package has configured the client.
            builder.ConfigureHttpClient(client => client.Timeout = clientTimeout);
        }

        var provider = services.BuildServiceProvider();
        var http = provider.GetRequiredService<IHttpClientFactory>().CreateClient("upstream");
        return new ResilientClient(http, provider);
    }
}

public sealed class ResilientClient(HttpClient http, ServiceProvider provider) : IDisposable
{
    public HttpClient Http { get; } = http;

    public void Dispose()
    {
        Http.Dispose();
        provider.Dispose();
    }
}
