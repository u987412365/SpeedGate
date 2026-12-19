using Xunit;

namespace SpeedGate.Network.Tests;

public class AdapterSelectionTests
{
    [Theory]
    [InlineData("이더넷 2-WFP Native MAC Layer LightWeight Filter-0000", true)]
    [InlineData("Wi-Fi-WFP 802.3 MAC Layer LightWeight Filter-0001", true)]
    [InlineData("Ethernet-QoS Packet Scheduler-0000", true)]
    [InlineData("이더넷 2-QoS 패킷 스케줄러-0000", true)]
    [InlineData("Microsoft NDIS Capture", true)]
    [InlineData("이더넷 2", false)]
    [InlineData("Intel Wi-Fi 6", false)]
    public void RecognizesFilterNames(string name, bool expected)
    {
        Assert.Equal(expected, AdapterMeter.IsFilter(name));
    }

    [Fact]
    public void KeepsRouteWhenTrafficAndMetricsChangeThenFailsOver()
    {
        var meter = new AdapterMeter();
        Dictionary<string, AdapterInfo> info = new()
        {
            ["a"] = new("LAN", RoutePriority.Preferred),
            ["b"] = new("Wi-Fi", RoutePriority.Gateway)
        };
        meter.Difference(new() { ["a"] = new(), ["b"] = new() }, info);
        var first = meter.Difference(new() { ["a"] = new(1, 1), ["b"] = new(500, 0) }, info);
        Assert.Equal("a", first[0].Id);
        info["a"] = new("renamed", RoutePriority.Gateway);
        info["b"] = new("Wi-Fi", RoutePriority.Preferred);
        var next = meter.Difference(new() { ["a"] = new(1, 1), ["b"] = new(900, 0) }, info);
        Assert.Equal("renamed", next[0].Name);
        Assert.Equal("b", meter.Difference(new() { ["b"] = new(950, 0) }, info)[0].Id);
    }

    [Fact]
    public void ReplacesLocalOnlyFallbackWhenGatewayBecomesAvailable()
    {
        var meter = new AdapterMeter();
        Dictionary<string, AdapterInfo> info = new() { ["a"] = new("LAN"), ["b"] = new("Wi-Fi") };
        meter.Difference(new() { ["a"] = new(), ["b"] = new() }, info);
        Assert.Equal("a", meter.Difference(new() { ["a"] = new(100, 0), ["b"] = new() }, info)[0].Id);
        info["b"] = new("Wi-Fi", RoutePriority.Gateway);
        Assert.Equal("b", meter.Difference(new() { ["a"] = new(200, 0), ["b"] = new() }, info)[0].Id);
    }
}
