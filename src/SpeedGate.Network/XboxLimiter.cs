using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Principal;

namespace SpeedGate.Network;

public static class XboxLimiter
{
    private const int FlowsPerFilter = 32;
    internal const int MaxFlows = FlowsPerFilter * 8;

    internal static string[] BuildFilters(TcpFlow[] flows)
    {
        if (flows.Length > MaxFlows)
        {
            throw new ArgumentOutOfRangeException(nameof(flows));
        }
        return flows.Chunk(FlowsPerFilter).Select(BuildFilter).ToArray();
    }

    private static string BuildFilter(TcpFlow[] flows)
    {
        return "inbound and !loopback and tcp and tcp.PayloadLength > 0 and (" +
            string.Join(" or ", flows.Select(f => f.Match)) + ")";
    }

    public static async Task<string> RunAsync(Action<string> report, CancellationToken stop)
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
            {
                return "제한하려면 앱을 닫고 관리자 권한으로 다시 실행하세요.";
            }
            using var target = XboxConnections.FindService();
            if (target == null)
            {
                return "GamingServicesNet 서비스를 찾을 수 없습니다. Xbox 다운로드를 시작하세요.";
            }

            using var single = new Semaphore(1, 1, @"Global\SpeedGate.XboxLimit");
            if (!single.WaitOne(0))
            {
                return "다른 창에서 제한이 실행 중입니다.";
            }
            try
            {
                return await TrackAsync(target, report, stop).ConfigureAwait(false);
            }
            finally
            {
                single.Release();
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            return "제한 해제 · 모니터링만 실행 중";
        }
        catch (Win32Exception ex)
        {
            return $"제한 중지 · Windows 오류 {ex.NativeErrorCode} · 서비스와 드라이버 상태를 확인하세요.";
        }
        catch (CryptographicException)
        {
            return "제한 중지 · WinDivert 파일 무결성 검사 실패";
        }
        catch (Exception ex)
        {
            return $"제한 중지 · 대상 또는 드라이버 확인 실패 (0x{ex.HResult:X8})";
        }
    }

    private static async Task<string> TrackAsync(Process target, Action<string> report, CancellationToken stop)
    {
        var started = target.StartTime;
        var pump = new DownloadPump();
        TcpFlow[] active = [];
        Task? running = null;
        CancellationTokenSource? shutdown = null;
        var idle = Stopwatch.StartNew();
        var period = Stopwatch.StartNew();
        long previous = 0;

        async Task CloseAsync()
        {
            if (shutdown == null)
            {
                return;
            }
            var source = shutdown;
            shutdown = null;
            using (source)
            {
                source.Cancel();
                await running!.ConfigureAwait(false);
            }
            active = [];
            running = null;
        }

        try
        {
            while (true)
            {
                stop.ThrowIfCancellationRequested();
                if (running?.IsCompleted == true)
                {
                    await running.ConfigureAwait(false);
                    stop.ThrowIfCancellationRequested();
                    return "제한 중지 · 드라이버가 종료됐습니다.";
                }
                if (target.HasExited)
                {
                    return "제한 해제 · 대상 프로세스가 종료됐습니다.";
                }
                var flows = XboxConnections.Read(target.Id);
                using var current = XboxConnections.FindService();
                if (target.HasExited || current?.Id != target.Id || current.StartTime != started)
                {
                    return "제한 해제 · 서비스 PID가 변경됐습니다.";
                }
                if (flows.Length > MaxFlows)
                {
                    return $"제한 중지 · 대상 TCP 연결 {flows.Length}개 (최대 {MaxFlows}개)";
                }

                if (!active.SequenceEqual(flows))
                {
                    await CloseAsync().ConfigureAwait(false);
                    stop.ThrowIfCancellationRequested();
                    if (flows.Length > 0 && !target.HasExited)
                    {
                        shutdown = CancellationTokenSource.CreateLinkedTokenSource(stop);
                        active = flows;
                        running = pump.RunAsync(BuildFilters(flows), shutdown.Token);
                    }
                }
                if (active.Length == 0)
                {
                    if (idle.Elapsed.TotalSeconds >= 30)
                    {
                        return "제한 해제 · 30초간 대상 TCP 연결이 없었습니다.";
                    }
                    report("대기 중 · Xbox 다운로드를 시작하세요. TCP 80/443 연결 확인 중");
                }
                else
                {
                    idle.Restart();
                    if (period.Elapsed.TotalSeconds >= 1)
                    {
                        long bytes = pump.BytesSent;
                        double rate = (bytes - previous) * 8d / period.Elapsed.TotalSeconds / 1_000_000;
                        report($"PID {target.Id} · TCP {flows.Length}개 · 제한 경유 {rate:N2} Mbps");
                        previous = bytes;
                        period.Restart();
                    }
                }
                await Task.Delay(300, stop).ConfigureAwait(false);
            }
        }
        finally
        {
            await CloseAsync().ConfigureAwait(false);
        }
    }
}
