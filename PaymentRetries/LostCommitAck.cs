using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;

namespace PaymentRetries;

// Stands in for a transient network error that arrives after the server committed.
public sealed class CommitAckLostException() : Exception("connection dropped after COMMIT");

public sealed class LostCommitAckInterceptor : DbTransactionInterceptor
{
    private int _failNextCommit;

    public void FailNextCommit() => _failNextCommit = 1;

    public override Task TransactionCommittedAsync(
        DbTransaction transaction,
        TransactionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref _failNextCommit, 0) == 1)
        {
            Console.WriteLine("   COMMIT done in the database, but the reply is lost");
            throw new CommitAckLostException();
        }

        return Task.CompletedTask;
    }
}

// Retries the way SqlServerRetryingExecutionStrategy does, but only on our fake error.
public sealed class RetryOnLostAck(ExecutionStrategyDependencies dependencies)
    : ExecutionStrategy(dependencies, maxRetryCount: 3, maxRetryDelay: TimeSpan.FromMilliseconds(50))
{
    protected override bool ShouldRetryOn(Exception exception) =>
        exception is CommitAckLostException;

    protected override void OnRetry() =>
        Console.WriteLine($"   execution strategy retries (attempt {ExceptionsEncountered.Count + 1})");
}
