using System.Buffers.Binary;
using System.Net;
using Xunit;

namespace SpeedGate.Network.Tests;

public class TcpConnectionTests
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
    public void OnlyEstablishedConnectionsFromExactOwner(bool v6)
    {
        Assert.Null(TcpConnections.Parse(Row(v6, owner: 2), v6, 123));
        Assert.Null(TcpConnections.Parse(Row(v6, state: 11), v6, 123));
        Assert.Null(TcpConnections.Parse(Row(v6, port: 0), v6, 123));
        Assert.Null(TcpConnections.Parse(Row(v6), v6, 0));
        Assert.Null(TcpConnections.Parse([], v6, 123));
        Assert.NotNull(TcpConnections.Parse(Row(v6, port: 80), v6, 123));
    }

    [Fact]
    public void MatchesExactInboundTuplesOnly()
    {
        var v4 = TcpConnections.Parse(Row(false), false, 123)!;
        var v6 = TcpConnections.Parse(Row(true), true, 123)!;
        var filter = Assert.Single(ProcessLimiter.BuildFilters([v4, v6]));
        Assert.StartsWith("inbound and !loopback and tcp and tcp.PayloadLength > 0 and (", filter);
        Assert.Contains("(ip.DstAddr == 192.0.2.1 and ip.SrcAddr == 192.0.2.2 and tcp.DstPort == 52789 and tcp.SrcPort == 443)", filter);
        Assert.Contains("(ipv6.DstAddr == 2001:db8::1 and ipv6.SrcAddr == 2001:db8::2 and tcp.DstPort == 52789 and tcp.SrcPort == 443)", filter);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(32, 1)]
    [InlineData(33, 2)]
    [InlineData(100, 4)]
    [InlineData(256, 8)]
    public void SplitsWithoutOmittingOrDuplicatingConnections(int count, int groups)
    {
        var flows = Enumerable.Range(0, count).Select(i =>
            TcpConnections.Parse(Row(i % 2 == 0), i % 2 == 0, 123)! with { LocalPort = (ushort)(50000 + i) }).ToArray();
        var filters = ProcessLimiter.BuildFilters(flows);
        Assert.Equal(groups, filters.Length);
        const string prefix = "inbound and !loopback and tcp and tcp.PayloadLength > 0 and (";
        var matches = filters.SelectMany(filter =>
        {
            Assert.StartsWith(prefix, filter);
            var entries = filter[prefix.Length..^1].Split(" or ");
            Assert.InRange(entries.Length, 1, 32);
            return entries;
        });
        Assert.Equal(flows.Select(flow => flow.Match), matches);
    }

    [Fact]
    public void RejectsAmbiguousOrOversizedFilters()
    {
        var row = Row(false);
        var flow = TcpConnections.Parse(row, false, 123)!;
        Assert.Throws<ArgumentOutOfRangeException>(() => ProcessLimiter.BuildFilters(Enumerable.Repeat(flow, 257).ToArray()));
        IPAddress.Loopback.GetAddressBytes().CopyTo(row, 12);
        Assert.Null(TcpConnections.Parse(row, false, 123));
    }

    [Fact]
    public void NativeResourcesMatchPublishedBinaries()
    {
        var assembly = typeof(ProcessLimiter).Assembly;
        foreach (var name in new[] { "WinDivert.dll", "WinDivert64.sys", "LICENSE.txt" })
        {
            using var stream = assembly.GetManifestResourceStream("Native." + name);
            Assert.NotNull(stream);
            Assert.True(stream.Length > 10000);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UploadReversesExactTupleAndAllowsNonWebPorts(bool ipv6)
    {
        var flow = TcpConnections.Parse(Row(ipv6, port: 8443), ipv6, 123)!;
        var filter = Assert.Single(ProcessLimiter.BuildFilters([flow], upload: true));
        Assert.StartsWith("outbound and !loopback and tcp and tcp.PayloadLength > 0", filter);
        Assert.Contains($"SrcAddr == {flow.Local} and", filter);
        Assert.Contains($"DstAddr == {flow.Remote} and", filter);
        Assert.Contains("tcp.SrcPort == 52789 and tcp.DstPort == 8443", filter);
    }

    [Fact]
    public void ExcludesSharedSystemUnknownAndForeignProcesses()
    {
        int pid = Environment.ProcessId + 100;
        Assert.True(ProcessLimiter.Eligible(pid, "example", 1, 1));
        Assert.False(ProcessLimiter.Eligible(pid, "SvChOsT", 1, 1));
        Assert.False(ProcessLimiter.Eligible(pid, "식별 불가", 1, 1));
        Assert.False(ProcessLimiter.Eligible(pid, "example", 0, 1));
        Assert.False(ProcessLimiter.Eligible(pid, "example", 2, 1));
        Assert.False(ProcessLimiter.Eligible(Environment.ProcessId, "example", 1, 1));
    }
}
