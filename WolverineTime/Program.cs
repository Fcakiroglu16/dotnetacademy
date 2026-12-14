using JasperFx.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Wolverine.Tracking;
using WolverineTime;

// Step 1: one fake clock, shared by the application and the tracked session.
var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 14, 9, 0, 0, TimeSpan.Zero));
using var host = await SettlementHost.StartAsync(clock);

// Step 2: start a watch the bank never confirms in time (100 checks = 16 hours).
var session = await host.InvokeMessageAndWaitAsync(new WatchSettlement(Guid.NewGuid(), SettledAfterChecks: 100));
Console.WriteLine($"{clock.GetUtcNow():HH:mm} watch started, waiting: " +
                  $"{session.Scheduled.MessagesOf<CheckSettlement>().Count()} check, " +
                  $"{session.Scheduled.MessagesOf<SettlementDeadline>().Count()} deadline");

// Step 3: move the clock in windows. Only what comes due inside a window runs.
session = await session.PlayScheduledMessagesAsync(advanceBy: 45.Minutes());
Console.WriteLine($"{clock.GetUtcNow():HH:mm} checks in this window: " +
                  $"{session.Executed.MessagesOf<CheckSettlement>().Count()}, " +
                  $"expired: {session.Executed.MessagesOf<SettlementExpired>().Any()}");

session = await session.PlayScheduledMessagesAsync(advanceBy: 44.Minutes());
Console.WriteLine($"{clock.GetUtcNow():HH:mm} checks in this window: " +
                  $"{session.Executed.MessagesOf<CheckSettlement>().Count()}, " +
                  $"expired: {session.Executed.MessagesOf<SettlementExpired>().Any()}");

// Step 4: the last minute reaches the 90-minute deadline.
session = await session.PlayScheduledMessagesAsync(advanceBy: 1.Minutes());
var expired = session.Executed.SingleMessage<SettlementExpired>();
Console.WriteLine($"{clock.GetUtcNow():HH:mm} deadline fired after {expired.Checks} checks, " +
                  $"saga saw the time {expired.At:HH:mm}");

// Step 5: a payment that settles on its third check finishes long before its deadline.
var quickStart = clock.GetUtcNow();
var quick = await host.InvokeMessageAndWaitAsync(new WatchSettlement(Guid.NewGuid(), SettledAfterChecks: 3));
quick = await quick.PlayScheduledMessagesAsync(advanceBy: 2.Hours());
var confirmed = quick.Executed.SingleMessage<SettlementConfirmed>();
Console.WriteLine($"second watch confirmed after {confirmed.Checks} checks, " +
                  $"{(confirmed.At - quickStart).TotalMinutes:0} minutes in, " +
                  $"expired: {quick.Executed.MessagesOf<SettlementExpired>().Any()}");

Console.WriteLine("outcome log:");
foreach (var line in host.Services.GetRequiredService<SettlementLog>().Lines)
{
    Console.WriteLine($"  {line}");
}
