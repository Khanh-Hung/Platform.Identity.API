namespace Platform.Identity.API.Infrastructure.Outbox;

public static class OutboxRetryDelayCalculator
{
    public static TimeSpan Calculate(int retryCount, int baseDelaySeconds, int maxDelaySeconds)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(retryCount, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(baseDelaySeconds, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxDelaySeconds, 1);

        var exponent = Math.Max(0, retryCount - 1);
        var delaySeconds = Math.Min(
            maxDelaySeconds,
            baseDelaySeconds * (int)Math.Pow(2, exponent));

        return TimeSpan.FromSeconds(delaySeconds);
    }
}
