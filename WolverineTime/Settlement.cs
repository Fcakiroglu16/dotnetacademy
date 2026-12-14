using JasperFx.Core;
using Wolverine;

namespace WolverineTime;

// Starts watching one payment until the bank confirms it settled.
public record WatchSettlement(Guid Id, int SettledAfterChecks);

// Both timers are saga timeouts: Wolverine schedules them and drops them
// once the saga is gone.
public record CheckSettlement(Guid Id) : TimeoutMessage(10.Minutes());

public record SettlementDeadline(Guid Id) : TimeoutMessage(90.Minutes());

// The two ways the watch can end.
public record SettlementConfirmed(Guid Id, int Checks, DateTimeOffset At);

public record SettlementExpired(Guid Id, int Checks, DateTimeOffset At);

public class SettlementWatch : Saga
{
    public Guid Id { get; set; }
    public int SettledAfterChecks { get; set; }
    public int Checks { get; set; }

    // Starting the saga schedules the first check and the overall deadline.
    public static (SettlementWatch, CheckSettlement, SettlementDeadline) Start(WatchSettlement command) =>
        (new SettlementWatch { Id = command.Id, SettledAfterChecks = command.SettledAfterChecks },
         new CheckSettlement(command.Id),
         new SettlementDeadline(command.Id));

    // Every check asks the (simulated) bank again. Time comes from the
    // TimeProvider in the container, never from DateTimeOffset.UtcNow.
    public object Handle(CheckSettlement check, TimeProvider time)
    {
        Checks++;

        if (Checks >= SettledAfterChecks)
        {
            MarkCompleted();
            return new SettlementConfirmed(Id, Checks, time.GetUtcNow());
        }

        return new CheckSettlement(Id);
    }

    public SettlementExpired Handle(SettlementDeadline deadline, TimeProvider time)
    {
        MarkCompleted();
        return new SettlementExpired(Id, Checks, time.GetUtcNow());
    }
}

// Records how each watch ended so the console app can print it.
public class SettlementLog
{
    public List<string> Lines { get; } = [];
}

public static class SettlementOutcomeHandler
{
    public static void Handle(SettlementConfirmed e, SettlementLog log) =>
        log.Lines.Add($"confirmed after {e.Checks} checks at {e.At:HH:mm}");

    public static void Handle(SettlementExpired e, SettlementLog log) =>
        log.Lines.Add($"expired after {e.Checks} checks at {e.At:HH:mm}");
}
