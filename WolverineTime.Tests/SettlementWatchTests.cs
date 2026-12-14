using JasperFx.Core;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Wolverine.Tracking;

namespace WolverineTime.Tests;

public class SettlementWatchTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 12, 14, 9, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _clock = new(Start);
    private IHost _host = null!;

    public async Task InitializeAsync() => _host = await SettlementHost.StartAsync(_clock);

    public async Task DisposeAsync()
    {
        await _host.StopAsync();
        _host.Dispose();
    }

    [Fact]
    public async Task starting_a_watch_only_schedules_the_timers()
    {
        var session = await _host.InvokeMessageAndWaitAsync(new WatchSettlement(Guid.NewGuid(), 100));

        Assert.Single(session.Scheduled.MessagesOf<CheckSettlement>());
        Assert.Single(session.Scheduled.MessagesOf<SettlementDeadline>());
        Assert.Empty(session.Executed.MessagesOf<CheckSettlement>());
        Assert.Equal(Start, _clock.GetUtcNow());
    }

    [Fact]
    public async Task a_window_plays_only_the_checks_that_come_due_inside_it()
    {
        var session = await _host.InvokeMessageAndWaitAsync(new WatchSettlement(Guid.NewGuid(), 100));

        session = await session.PlayScheduledMessagesAsync(advanceBy: 45.Minutes());

        // 09:10, 09:20, 09:30 and 09:40; the 09:50 check is still waiting.
        Assert.Equal(4, session.Executed.MessagesOf<CheckSettlement>().Count());
        Assert.Empty(session.Executed.MessagesOf<SettlementExpired>());
        Assert.Equal(Start.AddMinutes(45), session.Clock.GetUtcNow());
        Assert.Equal(Start.AddMinutes(45), _clock.GetUtcNow());
    }

    [Fact]
    public async Task the_deadline_fires_at_the_exact_time_it_was_due()
    {
        var session = await _host.InvokeMessageAndWaitAsync(new WatchSettlement(Guid.NewGuid(), 100));

        session = await session.PlayScheduledMessagesAsync(advanceBy: 89.Minutes());
        Assert.Empty(session.Executed.MessagesOf<SettlementExpired>());

        session = await session.PlayScheduledMessagesAsync(advanceBy: 1.Minutes());

        var expired = session.Executed.SingleMessage<SettlementExpired>();
        Assert.Equal(8, expired.Checks);
        Assert.Equal(Start.AddMinutes(90), expired.At);
    }

    [Fact]
    public async Task one_big_window_still_plays_every_message_in_due_order()
    {
        var session = await _host.InvokeMessageAndWaitAsync(new WatchSettlement(Guid.NewGuid(), 100));

        session = await session.PlayScheduledMessagesAsync(advanceBy: 3.Hours());

        // The deadline was scheduled first, so it wins the 10:30 tie with the
        // ninth check. That check is still played, finds no saga and is
        // dropped: nine checks ran, the saga counted eight, nothing follows.
        var expired = session.Executed.SingleMessage<SettlementExpired>();
        Assert.Equal(8, expired.Checks);
        Assert.Equal(Start.AddMinutes(90), expired.At);
        Assert.Equal(9, session.Executed.MessagesOf<CheckSettlement>().Count());
        Assert.Empty(session.Executed.MessagesOf<SettlementConfirmed>());
    }

    [Fact]
    public async Task a_settled_payment_ends_the_watch_before_the_deadline()
    {
        var session = await _host.InvokeMessageAndWaitAsync(new WatchSettlement(Guid.NewGuid(), 3));

        session = await session.PlayScheduledMessagesAsync(advanceBy: 2.Hours());

        var confirmed = session.Executed.SingleMessage<SettlementConfirmed>();
        Assert.Equal(3, confirmed.Checks);
        Assert.Equal(Start.AddMinutes(30), confirmed.At);
        Assert.Empty(session.Executed.MessagesOf<SettlementExpired>());
    }
}
