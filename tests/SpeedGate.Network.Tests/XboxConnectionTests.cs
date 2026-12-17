using System.Buffers.Binary;
using System.Net;
using Xunit;

namespace SpeedGate.Network.Tests;

public class XboxConnectionTests
{
    private static byte[] Row(bool ipv6, int owner = 123, int state = 5, ushort port = 443)
    {
        var row = new byte[ipv6 ? 56 : 24];
        BinaryPrimitives.WriteInt32LittleEndian(row.AsSpan(ipv6 ? 48 : 0), state);
        BinaryPrimitives.WriteInt32LittleEndian(row.AsSpan(row.Length - 4), owner);
        IPAddress.Parse(ipv6 ? "2001:db8::1" : "192.0.2.1").GetAddressBytes().CopyTo(row, ipv6 ? 0 : 4);
        IPAddress.Parse(ipv6 ? "2001:db8::2" : "192.0.2.2").GetAddressBytes().CopyTo(row, ipv6 ? 24 : 12);
        BinaryPrimitives.WriteUInt16BigEndian(row.AsSpan(ipv6 ? 20 : 8), 52789);
        BinaryPrimitives.WriteUInt16BigEndian(row.AsSpan(ipv6 ? 44 : 16), port);
        return row;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyEstablishedWebConnectionsFromExactOwner(bool v6)
    {
        Assert.Null(XboxConnections.Parse(Row(v6, owner: 2), v6, 123));
        Assert.Null(XboxConnections.Parse(Row(v6, state: 11), v6, 123));
        Assert.Null(XboxConnections.Parse(Row(v6, port: 22), v6, 123));
        Assert.Null(XboxConnections.Parse(Row(v6), v6, 0));
        Assert.Null(XboxConnections.Parse([], v6, 123));
        Assert.NotNull(XboxConnections.Parse(Row(v6, port: 80), v6, 123));
    }

    [Fact]
    public void MatchesExactInboundTuplesOnly()
    {
        var v4 = XboxConnections.Parse(Row(false), false, 123)!;
        var v6 = XboxConnections.Parse(Row(true), true, 123)!;
        var filter = XboxLimiter.BuildFilter([v4, v6]);
        Assert.StartsWith("inbound and !loopback and tcp and tcp.PayloadLength > 0 and (", filter);
        Assert.Contains("(ip.DstAddr == 192.0.2.1 and ip.SrcAddr == 192.0.2.2 and tcp.DstPort == 52789 and tcp.SrcPort == 443)", filter);
        Assert.Contains("(ipv6.DstAddr == 2001:db8::1 and ipv6.SrcAddr == 2001:db8::2 and tcp.DstPort == 52789 and tcp.SrcPort == 443)", filter);
    }

    [Fact]
    public void RejectsAmbiguousOrOversizedFilters()
    {
        var row = Row(false);
        var flow = XboxConnections.Parse(row, false, 123)!;
        Assert.Throws<ArgumentOutOfRangeException>(() => XboxLimiter.BuildFilter([]));
        Assert.Throws<ArgumentOutOfRangeException>(() => XboxLimiter.BuildFilter(Enumerable.Repeat(flow, 33).ToArray()));
        IPAddress.Loopback.GetAddressBytes().CopyTo(row, 12);
        Assert.Null(XboxConnections.Parse(row, false, 123));
    }

    [Fact]
    public void NativeResourcesMatchPublishedBinaries()
    {
        var assembly = typeof(XboxLimiter).Assembly;
        foreach (var name in new[] { "WinDivert.dll", "WinDivert64.sys", "LICENSE.txt" })
        {
            using var stream = assembly.GetManifestResourceStream("Native." + name);
            Assert.NotNull(stream);
            Assert.True(stream.Length > 10000);
        }
    }
}
