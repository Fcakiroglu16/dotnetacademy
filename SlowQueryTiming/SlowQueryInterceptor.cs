using System.Data.Common;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace SlowQueryTiming;

// One instance serves every DbContext, so all per-query state hangs off the DbCommand.
public sealed class SlowQueryInterceptor(TimeSpan threshold) : DbCommandInterceptor
{
    // Thread-safe, and an entry dies with its DbCommand even if the reader is never disposed.
    private readonly ConditionalWeakTable<DbCommand, ReaderClock> _openReaders = new();

    public override DbDataReader ReaderExecuted(
        DbCommand command, CommandExecutedEventData eventData, DbDataReader result)
    {
        StartClock(command, eventData);
        return result;
    }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command, CommandExecutedEventData eventData, DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        StartClock(command, eventData);
        return ValueTask.FromResult(result);
    }

    // Runs after the caller has read the last row it wanted.
    public override InterceptionResult DataReaderDisposing(
        DbCommand command, DataReaderDisposingEventData eventData, InterceptionResult result)
    {
        if (_openReaders.TryGetValue(command, out var clock))
        {
            _openReaders.Remove(command);
            var total = clock.TimeToFirstRow + Stopwatch.GetElapsedTime(clock.ReadingStarted);
            if (total >= threshold)
            {
                Console.WriteLine(
                    $"  [slow query] {total.TotalMilliseconds:N0} ms in total, " +
                    $"{clock.TimeToFirstRow.TotalMilliseconds:N0} ms to the first row, {eventData.ReadCount:N0} reads");
            }
        }

        return result;
    }

    private void StartClock(DbCommand command, CommandExecutedEventData eventData)
    {
        // What most slow-query loggers record: the wait until the first row is ready.
        Console.WriteLine($"  [ReaderExecuted] Duration = {eventData.Duration.TotalMilliseconds:N0} ms");
        _openReaders.AddOrUpdate(command, new ReaderClock(Stopwatch.GetTimestamp(), eventData.Duration));
    }

    private sealed record ReaderClock(long ReadingStarted, TimeSpan TimeToFirstRow);
}
