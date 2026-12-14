using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Wolverine;

namespace WolverineTime;

public static class SettlementHost
{
    // One host for the console app and the tests. The clock is passed in:
    // a FakeTimeProvider here becomes the clock Wolverine schedules with.
    public static Task<IHost> StartAsync(TimeProvider clock) =>
        Host.CreateDefaultBuilder()
            .UseEnvironment("Development")
            .UseWolverine(opts =>
            {
                opts.Discovery.DisableConventionalDiscovery()
                    .IncludeType<SettlementWatch>()
                    .IncludeType(typeof(SettlementOutcomeHandler));

                opts.Services.AddSingleton(clock);
                opts.Services.AddSingleton<SettlementLog>();
            })
            .ConfigureLogging(logging => logging.ClearProviders())
            .StartAsync();
}
