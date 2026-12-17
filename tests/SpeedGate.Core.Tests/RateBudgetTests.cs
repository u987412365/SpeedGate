using Xunit;

namespace SpeedGate.Core.Tests;

public class RateBudgetTests
{
    [Fact]
    public void InterleavedConnectionsShareOneFiftyMbpsSchedule()
    {
        var budget = new RateBudget();
        var tick = TimeSpan.Zero;
        for (int i = 0; i < 5000; i++)
        {
            tick += budget.Reserve(1000, tick);
            tick += budget.Reserve(1500, tick);
        }
        Assert.InRange(tick.TotalSeconds, 1.999, 2.001);
    }

    [Fact]
    public void IdleTimeCannotAccumulateUnlimitedCredit()
    {
        var budget = new RateBudget();
        var now = TimeSpan.FromHours(1);
        Assert.Equal(TimeSpan.Zero, budget.Reserve(125_000, now));
        Assert.InRange(budget.Reserve(6250, now).TotalMilliseconds, 0.99, 1.01);
    }

    [Fact]
    public void CoarseTimerStillPacesOverLongPeriods()
    {
        var budget = new RateBudget();
        double elapsed = 0;
        for (int i = 0; i < 25000; i++)
        {
            var delay = budget.Reserve(1500, TimeSpan.FromSeconds(elapsed));
            if (delay > TimeSpan.Zero)
            {
                elapsed += 0.015625;
            }
        }
        Assert.InRange(300 / elapsed, 49.8, 50.2);
    }

    [Fact]
    public void RejectsInvalidPacketLength()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RateBudget().Reserve(-1, TimeSpan.Zero));
    }
}

public class RateLimitsTests
{
    [Theory]
    [InlineData("0", "0")]
    [InlineData("0.99", "5")]
    [InlineData("50", "-1")]
    [InlineData("1", "1001")]
    [InlineData("", "10")]
    [InlineData("NaN", "50")]
    [InlineData("1,5", "20")]
    public void RejectsInvalidSettings(string down, string up) =>
        Assert.Null(RateLimits.Parse(down, up));

    [Fact]
    public void SupportsEitherDirectionAndDecimalRates()
    {
        Assert.Equal(new RateLimits(1, 0), RateLimits.Parse("1", "0"));
        Assert.Equal(new RateLimits(0, 1000), RateLimits.Parse("0", "1000"));
        Assert.Equal(new RateLimits(12.5m, 2), RateLimits.Parse("12.5", "2"));
    }

    [Fact]
    public void IndependentBudgetsPaceAnHourOfSimulatedTraffic()
    {
        var download = new RateBudget(12.5m);
        var upload = new RateBudget(2);
        var other = new RateBudget(1);
        var now = TimeSpan.Zero;
        for (int i = 0; i < 360000; i++)
        {
            var next = download.Reserve(15625, now);
            Assert.Equal(next, upload.Reserve(2500, now));
            Assert.Equal(next, other.Reserve(1250, now));
            now += next;
        }
        Assert.InRange(now.TotalSeconds, 3599.99, 3600.01);
    }
}
