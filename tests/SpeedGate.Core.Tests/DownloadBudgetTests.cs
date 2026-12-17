using Xunit;

namespace SpeedGate.Core.Tests;

public class DownloadBudgetTests
{
    [Fact]
    public void InterleavedConnectionsShareOneFiftyMbpsSchedule()
    {
        var budget = new DownloadBudget();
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
        var budget = new DownloadBudget();
        var now = TimeSpan.FromHours(1);
        Assert.Equal(TimeSpan.Zero, budget.Reserve(125_000, now));
        Assert.InRange(budget.Reserve(6250, now).TotalMilliseconds, 0.99, 1.01);
    }

    [Fact]
    public void CoarseTimerStillPacesOverLongPeriods()
    {
        var budget = new DownloadBudget();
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
        Assert.Throws<ArgumentOutOfRangeException>(() => new DownloadBudget().Reserve(-1, TimeSpan.Zero));
    }
}
