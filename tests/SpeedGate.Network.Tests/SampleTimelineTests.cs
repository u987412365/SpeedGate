using System.Buffers.Binary;
using System.Diagnostics;
using Xunit;

namespace SpeedGate.Network.Tests;

public class SampleTimelineTests
{
    private static readonly long Second = Stopwatch.Frequency;

    private static void Receive(SampleTimeline timeline, long timestamp, uint bytes)
    {
        Span<byte> header = stackalloc byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(header, 42);
        BinaryPrimitives.WriteUInt32LittleEndian(header[4..], bytes);
        timeline.Record(11, header, DateTime.UtcNow, timestamp);
    }

    private static Sample? Tick(SampleTimeline timeline, int second, long bytes = 0, long lost = 0)
        => timeline.Advance([new AdapterDelta("id", "LAN", new Bytes(bytes, 0))], null, lost, (_, _) => "test", second * Second);

    [Fact]
    public void BatchedOutOfOrderEventsUseOriginalIntervals()
    {
        var timeline = new SampleTimeline(0);
        Receive(timeline, 1, 2_000_000);
        Assert.Null(Tick(timeline, 1, 61_500_000));
        Assert.Null(Tick(timeline, 2, 61_500_000));

        // 한 번에 전달된 서로 다른 두 구간의 데이터
        Receive(timeline, Second, 61_500_000);
        Receive(timeline, Second - 1, 59_500_000);
        foreach (var result in new[] { Tick(timeline, 3), Tick(timeline, 4) })
        {
            Assert.NotNull(result);
            var measured = Assert.Single(result.Processes).Traffic;
            Assert.Equal(492m, TrafficRate.Mbps(measured.Received, result.Elapsed));
            Assert.Equal(Assert.Single(result.Adapters).Traffic, measured);
            Assert.Null(result.Warning);
        }
        var next = Tick(timeline, 5)!;
        Assert.Empty(next.Processes);
        Assert.Null(next.Warning);
    }

    [Fact]
    public void LateEventCannotInflateLaterSample()
    {
        var timeline = new SampleTimeline(0);
        Tick(timeline, 1);
        Tick(timeline, 2);
        Tick(timeline, 3);
        Receive(timeline, 1, 10);
        var sample = Tick(timeline, 4, lost: 3)!;
        Assert.Contains("마감 후 도착 1건", sample.Warning);
        Assert.Contains("ETW 손실 3건", sample.Warning);
        Assert.Empty(sample.Processes);
        var next = Tick(timeline, 5, lost: 3)!;
        Assert.Empty(next.Processes);
        Assert.Null(next.Warning);
        Assert.Empty(Tick(timeline, 6)!.Processes);
    }

    [Fact]
    public void DelayedTimerKeepsOriginalDenominatorAndAdapterDelta()
    {
        var timeline = new SampleTimeline(0);
        Tick(timeline, 2, 10);
        Receive(timeline, Second, 8);
        Tick(timeline, 3);
        var sample = Tick(timeline, 4)!;
        Assert.Equal(TimeSpan.FromSeconds(2), sample.Elapsed);
        Assert.Equal(10, Assert.Single(sample.Adapters).Traffic.Received);
        Assert.Equal(8, Assert.Single(sample.Processes).Traffic.Received);
    }
}
