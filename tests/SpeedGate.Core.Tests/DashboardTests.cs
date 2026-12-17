using Xunit;

namespace SpeedGate.Core.Tests;

public class DashboardTests
{
    [Theory]
    [InlineData("Mbps", "50.00")]
    [InlineData("MB/s", "6.25")]
    [InlineData("Kbps", "50,000.00")]
    public void UnitsConvertWithoutChangingTheLimit(string unit, string expected)
    {
        Assert.Equal(expected, DisplayRate.Format(50, unit));
    }

    [Fact]
    public void DistinguishesNoTrafficFromSmallTransfers()
    {
        Assert.Equal("—", DisplayRate.Format(0, "Mbps", true));
        Assert.Equal("—", DisplayRate.Format(null, "Mbps"));
        Assert.Equal("< 0.01", DisplayRate.Format(.003m, "Mbps", true));
        Assert.Equal("3.00", DisplayRate.Format(.003m, "Kbps", true));
    }

    [Fact]
    public void WindowExpiresAndDoesNotDuplicateOnUnitChange()
    {
        var history = new TrafficHistory();
        var start = DateTime.UnixEpoch;
        for (int i = 0; i <= 80; i++)
        {
            history.Add("one", new(start.AddSeconds(i), i, i * 2));
        }
        var data = history.Add("one", new(start.AddSeconds(80), 0, 0));
        Assert.Equal(61, data.Length);
        Assert.Equal(20, data[0].Down);
        Assert.Equal(160, data[^1].Up);
        Assert.Single(history.Add("one", new(start.AddSeconds(141), 1, 2)));
    }

    [Fact]
    public void AdapterChangesAndDisconnectionClearHistory()
    {
        var history = new TrafficHistory();
        history.Add("one", new(DateTime.UnixEpoch, 80, 20));
        var point = Assert.Single(history.Add("two", new(DateTime.UnixEpoch, 2, 1)));
        Assert.Equal(2, point.Down);
        Assert.Empty(history.Add(null, default));
    }
}
