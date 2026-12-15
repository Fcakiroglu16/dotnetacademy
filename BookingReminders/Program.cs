using BookingReminders;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;
using Wolverine.Persistence.Durability.ScheduledMessageManagement;

using var host = await BookingHost.StartAsync();
var bus = host.MessageBus();
var log = host.Services.GetRequiredService<ReminderLog>();

var alice = Guid.NewGuid();
var bob = Guid.NewGuid();
var carol = Guid.NewGuid();

// 1. Schedule reminders, tagged with the booking they belong to
foreach (var booking in new[] { alice, bob, carol })
{
    var tag = new DeliveryOptions { GroupId = BookingGroups.For(booking) };
    await bus.ScheduleAsync(new BookingReminder(booking, "payment"), TimeSpan.FromDays(3), tag);
    await bus.ScheduleAsync(new BookingReminder(booking, "check-in"), TimeSpan.FromDays(5), tag);
}

var all = await bus.QueryScheduledAsync(new ScheduledMessageQuery { MessageType = typeof(BookingReminder).FullName });
Console.WriteLine($"Scheduled reminders: {all.TotalCount}");
foreach (var (source, count) in all.CountsBySource) Console.WriteLine($"  held in {source}: {count}");

// 2. List one booking's reminders by its group id
var alicesReminders = await bus.QueryScheduledAsync(new ScheduledMessageQuery { GroupId = BookingGroups.For(alice) });
Console.WriteLine($"Alice has {alicesReminders.TotalCount} waiting, cancellable: {alicesReminders.Messages.All(m => m.IsCancellable)}");

// 3. Cancel a whole group straight from the bus and read what happened
var cancelled = await bus.CancelScheduledGroupAsync(BookingGroups.For(alice));
Console.WriteLine($"Cancel Alice -> Cancelled={cancelled.Cancelled} TooLate={cancelled.TooLate} NotCancellable={cancelled.NotCancellable}");

// 4. Cancel from a handler: CancelBooking returns a CancelScheduled side effect
await bus.InvokeAsync(new CancelBooking(bob));
var bobsReminders = await bus.QueryScheduledAsync(new ScheduledMessageQuery { GroupId = BookingGroups.For(bob) });
Console.WriteLine($"After CancelBooking, Bob has {bobsReminders.TotalCount} waiting");

// 5. Reschedule from a handler: MoveBooking pulls Carol's reminders forward to one second from now
await bus.InvokeAsync(new MoveBooking(carol, DateTimeOffset.UtcNow.AddSeconds(1)));
var carolFired = await log.WaitForAsync(r => r.BookingId == carol, TimeSpan.FromSeconds(10));
Console.WriteLine($"Carol's reminders fired after the move: {carolFired} ({log.Sent.Count(r => r.BookingId == carol)} sent)");

// 6. A handle cannot take back a message that already ran
var handle = await bus.ScheduleWithCancellationAsync(new BookingReminder(Guid.NewGuid(), "welcome"), TimeSpan.FromMilliseconds(200));
await log.WaitForAsync(r => r.Kind == "welcome", TimeSpan.FromSeconds(10));
var tooLate = await handle.CancelAsync();
Console.WriteLine($"Cancel after it ran -> Cancelled={tooLate.Cancelled} TooLate={tooLate.TooLate}");

// 7. An empty query is refused, so nothing gets wiped out by accident
try
{
    await bus.CancelScheduledAsync(new ScheduledMessageQuery());
}
catch (Exception e)
{
    Console.WriteLine($"Empty query refused: {e.GetType().Name}");
}

var left = await bus.QueryScheduledAsync(new ScheduledMessageQuery { MessageType = typeof(BookingReminder).FullName });
Console.WriteLine($"Reminders still waiting: {left.TotalCount}");
Console.WriteLine($"Reminders sent: {string.Join(", ", log.Sent.Select(r => r.Kind).Order())}");
