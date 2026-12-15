using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Wolverine;

namespace BookingReminders;

public static class BookingHost
{
    // No message store is configured, so scheduled messages wait in
    // Wolverine's in-memory scheduler: cancellable, but not durable.
    public static Task<IHost> StartAsync() =>
        Host.CreateDefaultBuilder()
            .UseEnvironment("Development")
            .UseWolverine(opts =>
            {
                opts.Discovery.DisableConventionalDiscovery()
                    .IncludeType(typeof(BookingReminderHandler))
                    .IncludeType(typeof(BookingCommandsHandler));

                opts.Services.AddSingleton<ReminderLog>();
            })
            .ConfigureLogging(logging => logging.ClearProviders())
            .StartAsync();
}
