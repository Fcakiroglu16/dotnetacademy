using System.Collections.Concurrent;
using Wolverine;

namespace BookingReminders;

// Records every reminder that actually fired, so the console and the tests can see it.
public class ReminderLog
{
    private readonly ConcurrentQueue<BookingReminder> _sent = new();

    public IReadOnlyCollection<BookingReminder> Sent => _sent.ToArray();

    public void Add(BookingReminder reminder) => _sent.Enqueue(reminder);

    public async Task<bool> WaitForAsync(Func<BookingReminder, bool> match, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (_sent.Any(match)) return true;
            await Task.Delay(50);
        }
        return _sent.Any(match);
    }
}

public static class BookingReminderHandler
{
    public static void Handle(BookingReminder reminder, ReminderLog log) => log.Add(reminder);
}

public static class BookingCommandsHandler
{
    // Cancel every reminder still waiting for this booking.
    public static CancelScheduled Handle(CancelBooking command)
        => CancelScheduled.ForGroup(BookingGroups.For(command.BookingId));

    // Move every reminder still waiting for this booking to the new time.
    public static RescheduleScheduled Handle(MoveBooking command)
        => RescheduleScheduled.ForGroup(BookingGroups.For(command.BookingId), command.NewReminderTime);
}
