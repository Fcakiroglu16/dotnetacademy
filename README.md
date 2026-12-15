# Wolverine 7: Cancel and Reschedule Scheduled Messages

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[Wolverine 7: Cancel and Reschedule Scheduled Messages](https://dotnetacademy.dev/lesson/wolverine-7-cancel-and-reschedule-scheduled-messages/489).

```csharp
var tag = new DeliveryOptions { GroupId = BookingGroups.For(booking) };
await bus.ScheduleAsync(new BookingReminder(booking, "payment"), TimeSpan.FromDays(3), tag);

var cancelled = await bus.CancelScheduledGroupAsync(BookingGroups.For(alice));

public static CancelScheduled Handle(CancelBooking command)
    => CancelScheduled.ForGroup(BookingGroups.For(command.BookingId));
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- `WolverineFx` 7.1.1
- No database, broker or Docker: scheduled messages wait in Wolverine's in-memory scheduler

## Projects

| Project | What it shows |
| --- | --- |
| `BookingReminders` | Booking reminders scheduled with a `GroupId`, listed with `QueryScheduledAsync`, cancelled from the bus and from a handler (`CancelScheduled`), moved with `RescheduleScheduled`, and a handle that reports `TooLate` |
| `BookingReminders.Tests` | Six xUnit tests: in-memory source, group cancel leaves other bookings alone, handler side effects cancel and reschedule, too-late results, and the refusal of an empty query |

## Run

```bash
dotnet run --project BookingReminders
dotnet test
```
