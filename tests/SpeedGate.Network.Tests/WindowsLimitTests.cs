using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Xunit;
using Xunit.Abstractions;

namespace SpeedGate.Network.Tests;

public class WindowsLimitTests(ITestOutputHelper output)
{
    private sealed class DriverFactAttribute : FactAttribute
    {
        public DriverFactAttribute()
        {
            if (!OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable("SPEEDGATE_TEST_DRIVER") != "1")
            {
                Skip = "별도 동의가 필요한 Windows 드라이버 통합 시험";
            }
        }
    }

    [Fact]
    public async Task ProcessExitCancelsLifetime()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var child = Process.Start(new ProcessStartInfo("cmd.exe", "/d /c more")
        {
            UseShellExecute = false,
            RedirectStandardInput = true
        })!;
        using var lifetime = new CancellationTokenSource();
        using var watch = new ProcessLimiter.ProcessWaitHandle(child.Id, lifetime);
        Assert.False(lifetime.IsCancellationRequested);
        child.StandardInput.Close();
        await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Task.Delay(3000, lifetime.Token));
    }

    [Fact]
    public void SharedUdpPortAcrossFamiliesIsExcluded()
    {
        var owners = new Dictionary<ushort, int>();
        byte[] v4 = [1,0,0,0, 0,0,0,0, 0xC0,1,0,0, 42,0,0,0];
        UdpEndpoints.Merge(owners, v4, false);
        Assert.Equal(42, owners[49153]);
        var v6 = new byte[32];
        v6[0] = 1;
        v4.AsSpan(8).CopyTo(v6.AsSpan(24));
        v6[28] = 43;
        UdpEndpoints.Merge(owners, v6, true);
        UdpEndpoints.Merge(owners, v4, false);
        Assert.Equal(0, owners[49153]);
        Assert.Equal("inbound and !loopback and udp and udp.SrcPort == 443 and (udp.DstPort == 49153)",
            Assert.Single(UdpEndpoints.Filters([49153], false)));
        Assert.Contains("udp.DstPort == 443 and (udp.SrcPort == 49153)", Assert.Single(UdpEndpoints.Filters([49153], true)));
    }

    [DriverFact]
    [Trait("Category", "Driver")]
    public async Task UdpOwnedPortPassesPacedPacketsAndStops()
    {
        using var client = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        using var sender = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        var local = (IPEndPoint)client.Client.LocalEndPoint!;
        var remote = (IPEndPoint)sender.Client.LocalEndPoint!;
        ushort port = (ushort)local.Port;
        Assert.Contains(port, UdpEndpoints.Read(Environment.ProcessId));
        string filter = Assert.Single(UdpEndpoints.Filters([port], false));
        Assert.True(WinDivertNative.WinDivertHelperCompileFilter(filter, 0, 0, 0, out _, out _));
        // Windows 루프백은 outbound다. 시험용 송신 포트와 수신 포트만 대상으로 한다.
        filter = filter.Replace("inbound and !loopback", "outbound and loopback")
            .Replace("SrcPort == 443", $"SrcPort == {remote.Port}");
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        var pump = new PacketPump(1);
        var work = pump.RunAsync([filter], stop.Token);
        var packet = new byte[1200];
        try
        {
            await Task.Delay(1000, stop.Token);
            var clock = Stopwatch.StartNew();
            for (int i = 0; i < 50; i++)
            {
                await sender.SendAsync(packet, local, stop.Token);
                Assert.Equal(packet.Length, (await client.ReceiveAsync(stop.Token)).Buffer.Length);
            }
            Assert.True(pump.BytesSent >= 49 * packet.Length);
            Assert.True(clock.ElapsedMilliseconds >= 400);
            output.WriteLine($"UDP 1 Mbps, 60000 bytes in {clock.ElapsedMilliseconds} ms");
        }
        finally
        {
            stop.Cancel();
            await work.WaitAsync(TimeSpan.FromSeconds(5));
        }
    }

    [DriverFact]
    [Trait("Category", "Driver")]
    public async Task TwoLoopbackDownloadsShareBudgetAndRelease()
    {
        // 실제 Xbox가 없는 러너에서도 Windows TCP 테이블과 제품 필터 문법을 검증한다.
        _ = TcpConnections.Read(Environment.ProcessId);
        using var service = TcpConnections.FindService();
        var inbound = ProcessLimiter.BuildFilters([
            new TcpFlow(IPAddress.Parse("192.0.2.1"), 49155, IPAddress.Parse("192.0.2.2"), 443),
            new TcpFlow(IPAddress.Parse("2001:db8::1"), 49156, IPAddress.Parse("2001:db8::2"), 80)
        ]);
        Assert.True(WinDivertNative.WinDivertHelperCompileFilter(Assert.Single(inbound), 0, 0, 0, out _, out _));
        var outbound = ProcessLimiter.BuildFilters(Enumerable.Range(0, 33).Select(i =>
            new TcpFlow(IPAddress.Parse("2001:db8::1"), (ushort)(50000 + i), IPAddress.Parse("2001:db8::2"), 8443))
            .ToArray(), upload: true);
        foreach (var filter in outbound)
        {
            Assert.True(WinDivertNative.WinDivertHelperCompileFilter(filter, 0, 0, 0, out _, out _));
        }
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(35));
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var endpoint = (IPEndPoint)listener.LocalEndpoint;
        using var first = new TcpClient();
        // 루프백의 대형 일괄 송신이 짧은 업로드 측정 구간을 압도하지 않도록 송신 버퍼를 제한한다.
        using var sender = new TcpClient { SendBufferSize = 16 * 1024 };
        await sender.ConnectAsync(endpoint, timeout.Token);
        using var uploadReceiver = await listener.AcceptTcpClientAsync(timeout.Token);
        using var second = new TcpClient();
        using var other = new TcpClient();
        await first.ConnectAsync(endpoint, timeout.Token);
        using var server1 = await listener.AcceptTcpClientAsync(timeout.Token);
        await second.ConnectAsync(endpoint, timeout.Token);
        using var server2 = await listener.AcceptTcpClientAsync(timeout.Token);
        await other.ConnectAsync(endpoint, timeout.Token);
        using var server3 = await listener.AcceptTcpClientAsync(timeout.Token);

        TcpFlow Flow(TcpClient client) => new(IPAddress.Loopback,
            (ushort)((IPEndPoint)client.Client.LocalEndPoint!).Port, IPAddress.Loopback, (ushort)endpoint.Port);

        // Windows는 루프백 양방향을 모두 outbound로 분류한다. 다운로드 두 연결과 별도의 업로드 연결을 동시에 측정한다.
        string[] filters = [.. new[] { first, second }.Select(client =>
            $"outbound and loopback and tcp.PayloadLength > 0 and {Flow(client).Match}")];
        using var stop = new CancellationTokenSource();
        var pump = new PacketPump();
        var upload = new PacketPump(10);
        string reverse = $"outbound and loopback and tcp.PayloadLength > 0 and {Flow(sender).Tuple(true)}";
        var work = Task.WhenAll(pump.RunAsync(filters, stop.Token), upload.RunAsync([reverse], stop.Token));
        try
        {
            await Task.Delay(1200, timeout.Token);
            if (work.IsCompleted)
            {
                await work;
            }
            await Transfer(server3, other, 256_000, timeout.Token);
            Assert.Equal(0, pump.BytesSent);
            async Task<double> MeasureUpload()
            {
                var timer = Stopwatch.StartNew();
                await Transfer(sender, uploadReceiver, 3_200_000, timeout.Token);
                return 25.6 / timer.Elapsed.TotalSeconds;
            }
            var reverseTransfer = MeasureUpload();
            var clock = Stopwatch.StartNew();
            await Task.WhenAll(Transfer(server1, first, 8_000_000, timeout.Token),
                Transfer(server2, second, 8_000_000, timeout.Token));
            double rate = 128 / clock.Elapsed.TotalSeconds;
            output.WriteLine($"Two TCP streams: {rate:F2} Mbps, paced bytes: {pump.BytesSent}");
            Assert.True(pump.BytesSent >= 15_900_000);
            Assert.InRange(rate, 40, 55);
            double up = await reverseTransfer;
            output.WriteLine($"Measured upload: {up:F2} Mbps, paced bytes: {upload.BytesSent}");
            Assert.True(upload.BytesSent >= 3_190_000);
            Assert.InRange(up, 8, 11);
        }
        finally
        {
            stop.Cancel();
            await work.WaitAsync(TimeSpan.FromSeconds(5));
        }
        await Transfer(server1, first, 128_000, timeout.Token);
        await Transfer(sender, uploadReceiver, 128_000, timeout.Token);
    }

    private static async Task Transfer(TcpClient sender, TcpClient receiver, int count, CancellationToken token)
    {
        var data = new byte[count];
        Random.Shared.NextBytes(data);
        var result = new byte[count];
        await Task.WhenAll(sender.GetStream().WriteAsync(data, token).AsTask(),
            receiver.GetStream().ReadExactlyAsync(result, token).AsTask());
        Assert.True(result.AsSpan().SequenceEqual(data));
    }
}
