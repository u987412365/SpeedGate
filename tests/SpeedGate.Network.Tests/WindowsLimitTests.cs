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
        first.SendBufferSize = 64 * 1024;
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

        // Windows는 루프백 양방향을 모두 outbound로 분류한다. 이 시험의 두 소켓만 지정한다.
        string[] filters = [.. new[] { first, second }.Select(client =>
            $"outbound and loopback and tcp.PayloadLength > 0 and {Flow(client).Match}")];
        using var stop = new CancellationTokenSource();
        var pump = new PacketPump();
        var upload = new PacketPump(10);
        string reverse = $"outbound and loopback and tcp.PayloadLength > 0 and {Flow(first).Tuple(true)}";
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
                await Transfer(first, server1, 3_200_000, timeout.Token);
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
        await Transfer(first, server1, 128_000, timeout.Token);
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
