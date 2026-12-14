# Wolverine 7: Testing Saga Timeouts by Advancing a Fake Clock

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[Wolverine 7: Testing Saga Timeouts by Advancing a Fake Clock](https://dotnetacademy.dev/lesson/wolverine-7-testing-saga-timeouts-by-advancing-a-fake-clock/487).

```csharp
opts.Services.AddSingleton(clock); // a FakeTimeProvider

public record CheckSettlement(Guid Id) : TimeoutMessage(10.Minutes());
public record SettlementDeadline(Guid Id) : TimeoutMessage(90.Minutes());

var session = await host.InvokeMessageAndWaitAsync(new WatchSettlement(Guid.NewGuid(), SettledAfterChecks: 100));
session = await session.PlayScheduledMessagesAsync(advanceBy: 45.Minutes());
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- No database, broker or Docker: the saga uses Wolverine's in-memory saga storage

## Projects

| Project | What it shows |
| --- | --- |
| `WolverineTime` | A settlement-watch saga with a 10-minute check and a 90-minute deadline, a host that registers a `FakeTimeProvider`, and a console run that advances the clock in windows |
| `WolverineTime.Tests` | Five xUnit tests: windows play only what is due, the deadline fires at its exact time, a tie between deadline and check, and early settlement |

## Run

```bash
dotnet run --project WolverineTime
dotnet test
```
