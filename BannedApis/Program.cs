using System.Net;
using BannedApis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

var services = new ServiceCollection();

// A fixed clock: 09:00 UTC, so the output is the same on every machine.
var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero));
services.AddSingleton<TimeProvider>(clock);

// A typed client from IHttpClientFactory; the stub handler keeps the sample offline.
services.AddHttpClient<GreetingService>(c => c.BaseAddress = new Uri("https://users.example"))
        .ConfigurePrimaryHttpMessageHandler(() => new StubUsersHandler());

using ServiceProvider provider = services.BuildServiceProvider();
var greetings = provider.GetRequiredService<GreetingService>();

Console.WriteLine($"09:00 UTC -> {await greetings.GetGreetingAsync("ada")}");
clock.Advance(TimeSpan.FromHours(6));
Console.WriteLine($"15:00 UTC -> {await greetings.GetGreetingAsync("ada")}");

internal sealed class StubUsersHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("Ada Lovelace") });
}
