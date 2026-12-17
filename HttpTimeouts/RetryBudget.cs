namespace HttpTimeouts;

public static class RetryBudget
{
    // The longest one logical call can take when no total timeout caps it:
    // every attempt runs until its own timeout, plus exponential backoff
    // (baseDelay, 2 x baseDelay, 4 x baseDelay, ...) between attempts, without jitter.
    public static TimeSpan WorstCase(TimeSpan attemptTimeout, int retries, TimeSpan baseDelay)
    {
        var total = attemptTimeout * (retries + 1);
        for (var retry = 0; retry < retries; retry++)
        {
            total += baseDelay * Math.Pow(2, retry);
        }

        return total;
    }
}
