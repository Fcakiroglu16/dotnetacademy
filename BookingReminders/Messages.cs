namespace BookingReminders;

// A reminder that should only go out while its booking is still alive.
public record BookingReminder(Guid BookingId, string Kind);

// Commands that change a booking after its reminders were scheduled.
public record CancelBooking(Guid BookingId);
public record MoveBooking(Guid BookingId, DateTimeOffset NewReminderTime);

public static class BookingGroups
{
    // The group id is rebuilt from the booking id, so nothing has to be stored
    // to find the scheduled reminders again later.
    public static string For(Guid bookingId) => $"booking/{bookingId}";
}
