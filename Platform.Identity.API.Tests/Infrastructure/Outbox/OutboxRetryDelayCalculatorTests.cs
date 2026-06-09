using Platform.Messaging.Helpers;
using Xunit;

namespace Platform.Identity.API.Tests.Infrastructure.Outbox;

public sealed class OutboxRetryDelayCalculatorTests
{
    [Fact]
    public void Calculate_WhenFirstRetry_AddsJitterWithinExpectedRange()
    {
        var delay = RetryDelayCalculator.Calculate(1, 5, 60, new Random(123));

        Assert.InRange(delay, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(6));
    }

    [Fact]
    public void Calculate_WhenRetryCountGrows_CapsAtMaxDelay()
    {
        var delay = RetryDelayCalculator.Calculate(10, 5, 60, new Random(123));

        Assert.Equal(TimeSpan.FromSeconds(60), delay);
    }

    [Fact]
    public void Calculate_WhenCalledMultipleTimes_CanSpreadRetries()
    {
        var delays = Enumerable.Range(0, 20)
            .Select(seed => RetryDelayCalculator.Calculate(2, 5, 60, new Random(seed)).TotalSeconds)
            .Distinct()
            .OrderBy(x => x)
            .ToArray();

        Assert.NotEmpty(delays);
        Assert.All(delays, delay => Assert.InRange(delay, 10, 12));
        Assert.True(delays.Length > 1);
    }
}
