using Platform.Identity.API.Infrastructure.Outbox;
using Xunit;

namespace Platform.Identity.API.Tests.Infrastructure.Outbox;

public sealed class OutboxRetryDelayCalculatorTests
{
    [Fact]
    public void Calculate_WhenFirstRetry_ReturnsBaseDelay()
    {
        var delay = OutboxRetryDelayCalculator.Calculate(1, 5, 60);

        Assert.Equal(TimeSpan.FromSeconds(5), delay);
    }

    [Fact]
    public void Calculate_WhenRetryCountGrows_CapsAtMaxDelay()
    {
        var delay = OutboxRetryDelayCalculator.Calculate(10, 5, 60);

        Assert.Equal(TimeSpan.FromSeconds(60), delay);
    }
}
