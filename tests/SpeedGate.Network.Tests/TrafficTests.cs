using System.Buffers.Binary;
using Xunit;

namespace SpeedGate.Network.Tests;

public class TrafficTests
{
    private static byte[] Header(int pid, uint bytes)
    {
        var data = new byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(data, pid);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(4), bytes);
        return data;
    }

    [Theory]
    [InlineData(10, 11)]
    [InlineData(26, 27)]
    [InlineData(42, 43)]
    [InlineData(58, 59)]
    public void SumsEachProtocolAndDirection(int send, int receive)
    {
        var meter = new TrafficMeter();
        meter.Record(send, Header(7, 20), DateTime.Now);
        meter.Record(receive, Header(7, 100), DateTime.Now);
        meter.Record(receive, Header(7, 150), DateTime.Now);
        var row = Assert.Single(meter.Drain((_, _) => "game").Rows);
        Assert.Equal(new Measurement(7, "game", new Bytes(250, 20)), row);
        Assert.Empty(meter.Drain((_, _) => null).Rows);
    }

    [Fact]
    public void SeparatesPidsAndOrdersByCombinedVolume()
    {
        var meter = new TrafficMeter();
        meter.Record(11, Header(1, 3), DateTime.Now);
        meter.Record(42, Header(2, 2), DateTime.Now);
        meter.Record(27, Header(2, 2), DateTime.Now);
        var rows = meter.Drain((_, _) => "same").Rows;
        Assert.Equal([2, 1], rows.Select(x => x.Pid));
        Assert.Equal(new Bytes(2, 2), rows[0].Traffic);
    }

    [Fact]
    public void IgnoresRetransmitControlEmptyAndTruncatedEvents()
    {
        var meter = new TrafficMeter();
        meter.Record(14, Header(1, 4), DateTime.Now);
        meter.Record(12, Header(1, 4), DateTime.Now);
        meter.Record(11, [1, 2], DateTime.Now);
        meter.Record(10, Header(1, 0), DateTime.Now);
        Assert.Empty(meter.Drain((_, _) => null).Rows);
    }

    [Fact]
    public void PreservesUnknownTrafficAndWideByteCounts()
    {
        var meter = new TrafficMeter();
        meter.Record(11, Header(7, uint.MaxValue), DateTime.Now);
        meter.Record(11, Header(7, 2), DateTime.Now);
        var row = Assert.Single(meter.Drain((_, _) => null).Rows);
        Assert.Equal("식별 불가", row.Name);
        Assert.Equal(4294967297L, row.Traffic.Received);
    }

    [Fact]
    public void DoesNotAssignOldTrafficToReusedPid()
    {
        Assert.Null(TrafficMeter.Resolve(Environment.ProcessId, DateTime.UnixEpoch));
        Assert.NotNull(TrafficMeter.Resolve(Environment.ProcessId, DateTime.Now.AddSeconds(1)));
    }

    [Fact]
    public void LimitsDistinctPidsPerSample()
    {
        var meter = new TrafficMeter();
        for (int pid = 1; pid <= 4097; pid++)
        {
            meter.Record(10, Header(pid, 1), DateTime.Now);
        }
        var result = meter.Drain((_, _) => null);
        Assert.True(result.Overflow);
        Assert.Equal(4096, result.Rows.Length);
        Assert.False(meter.Drain((_, _) => null).Overflow);
    }

    [Fact]
    public void HandlesAdapterResetAdditionAndRemoval()
    {
        var meter = new AdapterMeter();
        Dictionary<string, AdapterInfo> names = new() { ["a"] = new("LAN"), ["b"] = new("Wi-Fi") };
        Assert.Empty(meter.Difference(new() { ["a"] = new(100, 200) }, names));
        var first = meter.Difference(new() { ["a"] = new(110, 220), ["b"] = new(500, 300) }, names);
        Assert.Equal(new AdapterDelta("a", "LAN", new Bytes(10, 20)), Assert.Single(first));
        var second = meter.Difference(new() { ["a"] = new(1, 1), ["b"] = new(503, 305) }, names);
        Assert.Equal(new AdapterDelta("b", "Wi-Fi", new Bytes(3, 5)), Assert.Single(second));
        Assert.Empty(meter.Difference([], names));
        Assert.Empty(meter.Difference(new() { ["a"] = new(600, 700) }, names));
    }

    [Fact]
    public void DoesNotMultiplyMirroredTrafficAcrossFiveAdapters()
    {
        var meter = new AdapterMeter();
        var names = Enumerable.Range(1, 5).ToDictionary(i => i.ToString(), i => new AdapterInfo($"LAN {i}"));
        meter.Difference(names.Keys.ToDictionary(id => id, _ => new Bytes()), names);
        var result = meter.Difference(names.Keys.ToDictionary(id => id, _ => new Bytes(12_300_000, 0)), names);
        Assert.Equal(5, result.Length);
        Assert.Equal("LAN 1", result[0].Name);
        Assert.All(result, adapter => Assert.Equal(98.4m,
            TrafficRate.Mbps(adapter.Traffic.Received, TimeSpan.FromSeconds(1))));
    }

    [Fact]
    public void BusiestAdapterKeepsBothDirectionsTogether()
    {
        var meter = new AdapterMeter();
        Dictionary<string, AdapterInfo> names = new() { ["a"] = new("LAN"), ["b"] = new("Wi-Fi") };
        meter.Difference(new() { ["a"] = new(), ["b"] = new() }, names);
        var result = meter.Difference(new() { ["a"] = new(40, 50), ["b"] = new(100, 1) }, names);
        Assert.Equal(new AdapterDelta("b", "Wi-Fi", new Bytes(100, 1)), result[0]);
    }

    [Fact]
    public void UsesActualElapsedTime()
    {
        Assert.Equal(50m, TrafficRate.Mbps(12_500_000, TimeSpan.FromSeconds(2)));
        Assert.Equal(0.000016m, TrafficRate.Mbps(1, TimeSpan.FromMilliseconds(500)));
        Assert.Throws<ArgumentOutOfRangeException>(() => TrafficRate.Mbps(100, TimeSpan.Zero));
    }
}
