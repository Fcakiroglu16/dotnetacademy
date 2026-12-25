# EF Core Slow Query Logging: Time the Whole Data Reader

![cover](cover.png)

Source code for the dotnetacademy.dev lesson
[EF Core Slow Query Logging: Time the Whole Data Reader](https://dotnetacademy.dev/lesson/ef-core-slow-query-logging-time-the-whole-data-reader/509).

```csharp
private void StartClock(DbCommand command, CommandExecutedEventData eventData)
{
    // What most slow-query loggers record: the wait until the first row is ready.
    Console.WriteLine($"  [ReaderExecuted] Duration = {eventData.Duration.TotalMilliseconds:N0} ms");
    _openReaders.AddOrUpdate(command, new ReaderClock(Stopwatch.GetTimestamp(), eventData.Duration));
}
// ...
var total = clock.TimeToFirstRow + Stopwatch.GetElapsedTime(clock.ReadingStarted);
```

## Requirements

- .NET 11 SDK (`global.json` pins `11.0.100`, rolls forward to newer feature bands)
- `Microsoft.EntityFrameworkCore.Sqlite` 11.0.1 (restored from NuGet). The database is in-memory SQLite: no server, no Docker

## Projects

| Project | What it shows |
| --- | --- |
| `SlowQueryTiming` | A `DbCommandInterceptor` that starts a clock in `ReaderExecuted` and logs the total in `DataReaderDisposing`, run against 300,000 rows: a small page, a streamed export and an export sorted on an unindexed column |

## Run

```bash
dotnet run --project SlowQueryTiming
```
