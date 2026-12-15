using BookingReminders;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Wolverine;
using Wolverine.Persistence.Durability.ScheduledMessageManagement;

namespace BookingReminders.Tests;

public class ScheduledReminderTests : IAsyncLifetime
{
    private IHost _host = null!;
    private IMessageBus _bus = null!;
    private ReminderLog _log = null!;

    public async Task InitializeAsync()
    {
        _host = await BookingHost.StartAsync();
        _bus = _host.MessageBus();
        _log = _host.Services.GetRequiredService<ReminderLog>();
    }

    public async Task DisposeAsync()
    {
        await _host.StopAsync();
        _host.Dispose();
    }

    private async Task ScheduleTwoRemindersAsync(Guid booking)
    {
        var tag = new DeliveryOptions { GroupId = BookingGroups.For(booking) };
        await _bus.ScheduleAsync(new BookingReminder(booking, "payment"), TimeSpan.FromDays(3), tag);
        await _bus.ScheduleAsync(new BookingReminder(booking, "check-in"), TimeSpan.FromDays(5), tag);
    }

    private async Task<int> WaitingForAsync(Guid booking) =>
        (await _bus.QueryScheduledAsync(new ScheduledMessageQuery { GroupId = BookingGroups.For(booking) })).TotalCount;

    [Fact]
    public async Task Without_a_message_store_reminders_wait_in_memory_and_are_cancellable()
    {
        var booking = Guid.NewGuid();
        await ScheduleTwoRemindersAsync(booking);

        var results = await _bus.QueryScheduledAsync(new ScheduledMessageQuery { GroupId = BookingGroups.For(booking) });

        Assert.Equal(2, results.TotalCount);
        Assert.Equal(2, results.CountsBySource[ScheduledMessageSource.InMemory]);
        Assert.All(results.Messages, m =>
        {
            Assert.Equal(ScheduledMessageSource.InMemory, m.Source);
            Assert.True(m.IsCancellable);
            Assert.Equal(BookingGroups.For(booking), m.GroupId);
        });
    }

    [Fact]
    public async Task Cancelling_a_group_cancels_only_that_booking()
    {
        var alice = Guid.NewGuid();
        var bob = Guid.NewGuid();
        await ScheduleTwoRemindersAsync(alice);
        await ScheduleTwoRemindersAsync(bob);

        var result = await _bus.CancelScheduledGroupAsync(BookingGroups.For(alice));

        Assert.Equal(2, result.Cancelled);
        Assert.Equal(0, result.TooLate);
        Assert.Equal(0, result.NotCancellable);
        Assert.Equal(0, await WaitingForAsync(alice));
        Assert.Equal(2, await WaitingForAsync(bob));
    }

    [Fact]
    public async Task CancelBooking_handler_cancels_the_reminders_as_a_side_effect()
    {
        var booking = Guid.NewGuid();
        await ScheduleTwoRemindersAsync(booking);

        await _bus.InvokeAsync(new CancelBooking(booking));

        Assert.Equal(0, await WaitingForAsync(booking));
    }

    [Fact]
    public async Task MoveBooking_handler_reschedules_the_reminders_so_they_fire_at_the_new_time()
    {
        var booking = Guid.NewGuid();
        await ScheduleTwoRemindersAsync(booking);

        await _bus.InvokeAsync(new MoveBooking(booking, DateTimeOffset.UtcNow.AddMilliseconds(500)));

        var fired = await _log.WaitForAsync(r => r.BookingId == booking && r.Kind == "check-in", TimeSpan.FromSeconds(10));
        Assert.True(fired);
        Assert.Equal(2, _log.Sent.Count(r => r.BookingId == booking));
        Assert.Equal(0, await WaitingForAsync(booking));
    }

    [Fact]
    public async Task Cancelling_a_message_that_already_ran_is_reported_as_too_late()
    {
        var handle = await _bus.ScheduleWithCancellationAsync(
            new BookingReminder(Guid.NewGuid(), "welcome"), TimeSpan.FromMilliseconds(200));
        Assert.True(await _log.WaitForAsync(r => r.Kind == "welcome", TimeSpan.FromSeconds(10)));

        var result = await handle.CancelAsync();

        Assert.Equal(0, result.Cancelled);
        Assert.Equal(1, result.TooLate);
        Assert.False(result.AnyChanged);
    }

    [Fact]
    public async Task A_query_without_any_filter_is_refused()
    {
        var booking = Guid.NewGuid();
        await ScheduleTwoRemindersAsync(booking);

        await Assert.ThrowsAsync<ArgumentException>(() => _bus.CancelScheduledAsync(new ScheduledMessageQuery()));
        Assert.Equal(2, await WaitingForAsync(booking));
    }
}
