using SpeedGate.Core;
using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Principal;

namespace SpeedGate.Network;

public static class ProcessLimiter
{
    private const int FlowsPerFilter = 32;
    internal const int MaxFlows = FlowsPerFilter * 8;

    internal static string[] BuildFilters(TcpFlow[] flows, bool upload = false)
    {
        if (flows.Length > MaxFlows)
        {
            throw new ArgumentOutOfRangeException(nameof(flows));
        }
        return flows.Chunk(FlowsPerFilter).Select(chunk => BuildFilter(chunk, upload)).ToArray();
    }

    private static string BuildFilter(TcpFlow[] flows, bool upload)
    {
        return (upload ? "outbound" : "inbound") + " and !loopback and tcp and tcp.PayloadLength > 0 and (" +
            string.Join(" or ", flows.Select(f => f.Tuple(upload))) + ")";
    }

    internal static bool Eligible(int pid, string name, int session, int ownSession) =>
        pid > 4 && pid != Environment.ProcessId && session == ownSession && session > 0 &&
        !string.IsNullOrWhiteSpace(name) && name != "식별 불가" &&
        name.ToLowerInvariant() is not ("svchost" or "system" or "winlogon" or "csrss" or "speedgate" or "dwm");

    private static Process? OpenTarget(int pid, bool xbox) =>
        xbox ? TcpConnections.FindService() : Process.GetProcessById(pid);

    private static bool Matches(Process? target, int pid, string name, DateTime observed, bool xbox)
    {
        using var own = Process.GetCurrentProcess();
        return target != null && target.Id == pid && !target.HasExited &&
            target.ProcessName.Equals(name, StringComparison.OrdinalIgnoreCase) &&
            target.StartTime.ToUniversalTime() <= observed.ToUniversalTime() &&
            (xbox || Eligible(pid, name, target.SessionId, own.SessionId));
    }

    public static bool CanLimit(int pid, string name, DateTime observed)
    {
        try
        {
            bool xbox = name.Equals("gamingservicesnet", StringComparison.OrdinalIgnoreCase);
            using var target = OpenTarget(pid, xbox);
            return Matches(target, pid, name, observed, xbox);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception
            or NotSupportedException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static async Task<string> RunAsync(int pid, string name, DateTime observed,
        Func<RateLimits> readLimits, Action<string> report, CancellationToken stop)
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
            {
                return "제한하려면 앱을 닫고 관리자 권한으로 다시 실행하세요.";
            }
            bool xbox = name.Equals("gamingservicesnet", StringComparison.OrdinalIgnoreCase);
            using var target = OpenTarget(pid, xbox);
            if (target == null || !Matches(target, pid, name, observed, xbox))
            {
                return "제한 불가 · 보호된 프로세스이거나 대상이 변경됐습니다.";
            }

            using var single = new Semaphore(1, 1, $@"Global\SpeedGate.TcpLimit.{pid}");
            if (!single.WaitOne(0))
            {
                return "다른 창에서 제한이 실행 중입니다.";
            }
            try
            {
                using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(stop);
                using var exited = new ProcessWaitHandle(pid, lifetime);
                try
                {
                    return await TrackAsync(target, xbox, readLimits, report, lifetime.Token).ConfigureAwait(false);
                }
                catch (Exception ex) when ((ex is OperationCanceledException or ArgumentException or InvalidOperationException or Win32Exception)
                    && target.HasExited)
                {
                    return "제한 해제 · 대상 프로세스가 종료됐습니다.";
                }
            }
            finally
            {
                single.Release();
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            return "제한 해제 완료";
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

    internal sealed class ProcessWaitHandle : WaitHandle
    {
        private readonly RegisteredWaitHandle? _registration;

        public ProcessWaitHandle(int pid, CancellationTokenSource lifetime)
        {
            // SYNCHRONIZE만 요청해 서비스에 전체 접근 권한을 요구하지 않는다.
            var handle = OpenProcess(0x00100000, false, pid);
            if (handle.IsInvalid) throw new Win32Exception();
            SafeWaitHandle = handle;
            _registration = ThreadPool.RegisterWaitForSingleObject(this, (_, _) =>
            {
                try { lifetime.Cancel(); }
                catch (ObjectDisposedException) { } // 종료와 사용자 해제가 겹쳤다.
            }, null, Timeout.Infinite, executeOnlyOnce: true);
        }

        protected override void Dispose(bool explicitDisposing)
        {
            if (explicitDisposing) _registration?.Unregister(null);
            base.Dispose(explicitDisposing);
        }
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    private static extern Microsoft.Win32.SafeHandles.SafeWaitHandle OpenProcess(uint access, bool inherit, int pid);

    private static async Task<string> TrackAsync(Process target, bool xbox, Func<RateLimits> readLimits,
        Action<string> report, CancellationToken stop)
    {
        var started = target.StartTime;
        RateLimits? applied = null;
        PacketPump? down = null;
        PacketPump? up = null;
        TcpFlow[] active = [];
        ushort[] activeUdp = [];
        Task? running = null;
        CancellationTokenSource? shutdown = null;
        var idle = Stopwatch.StartNew();
        var period = Stopwatch.StartNew();
        var samples = new Queue<(double Time, long Down, long Up)>();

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
            activeUdp = [];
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
                var flows = TcpConnections.Read(target.Id);
                ushort[] ports = xbox ? [] : UdpEndpoints.Read(target.Id);
                using var current = xbox ? TcpConnections.FindService() : Process.GetProcessById(target.Id);
                if (target.HasExited || current?.Id != target.Id || current.StartTime != started)
                {
                    return "제한 해제 · 대상 PID가 변경됐습니다.";
                }
                if (flows.Length > MaxFlows)
                {
                    return $"제한 중지 · 대상 TCP 연결 {flows.Length}개 (최대 {MaxFlows}개)";
                }

                if (ports.Length > 256)
                {
                    return "제한 중지 · UDP 포트 256개 초과";
                }
                string status = $"TCP {flows.Length}" + (xbox ? "" : $" · UDP/443 포트 {ports.Length}");
                var requested = readLimits();
                if (!requested.IsValid)
                {
                    return "제한 중지 · 잘못된 속도 설정";
                }
                if (requested != applied || !active.SequenceEqual(flows) || !activeUdp.SequenceEqual(ports))
                {
                    await CloseAsync().ConfigureAwait(false);
                    stop.ThrowIfCancellationRequested();
                    if (requested != applied)
                    {
                        applied = requested;
                        down = requested.Download > 0 ? new PacketPump(requested.Download) : null;
                        up = requested.Upload > 0 ? new PacketPump(requested.Upload) : null;
                        samples.Clear();
                        period.Restart();
                    }
                    if ((flows.Length > 0 || ports.Length > 0) && !target.HasExited)
                    {
                        shutdown = CancellationTokenSource.CreateLinkedTokenSource(stop);
                        active = flows;
                        activeUdp = ports;
                        running = RunDirectionsAsync(active, ports, down, up, shutdown.Token);
                    }
                }
                if (active.Length == 0 && activeUdp.Length == 0)
                {
                    if (idle.Elapsed.TotalSeconds >= 30)
                    {
                        return "제한 해제 · 30초간 대상 연결이 없었습니다.";
                    }
                    samples.Clear();
                    period.Restart();
                    report("연결 대기 중");
                }
                else
                {
                    idle.Restart();
                    double now = period.Elapsed.TotalSeconds;
                    long received = down?.BytesSent ?? 0;
                    long sent = up?.BytesSent ?? 0;
                    if (samples.Count == 0)
                    {
                        samples.Enqueue((now, received, sent));
                        report($"{status} · 측정 중");
                    }
                    else if (now - samples.Last().Time >= 1)
                    {
                        var first = samples.Peek();
                        string Rate(PacketPump? pump, long bytes) => pump == null ? "—"
                            : (bytes * 8d / (now - first.Time) / 1_000_000).ToString("F2");
                        report($"{status} · 경유 ↓{Rate(down, received - first.Down)} ↑{Rate(up, sent - first.Up)} Mbps");
                        samples.Enqueue((now, received, sent));
                        if (samples.Count > 4)
                        {
                            samples.Dequeue();
                        }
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

    private static async Task RunDirectionsAsync(TcpFlow[] flows, ushort[] ports, PacketPump? down, PacketPump? up,
        CancellationToken stop)
    {
        using var pair = CancellationTokenSource.CreateLinkedTokenSource(stop);
        var tasks = new List<Task>(2);
        if (down != null)
        {
            tasks.Add(down.RunAsync([.. BuildFilters(flows), .. UdpEndpoints.Filters(ports, false)], pair.Token));
        }
        if (up != null)
        {
            tasks.Add(up.RunAsync([.. BuildFilters(flows, upload: true), .. UdpEndpoints.Filters(ports, true)], pair.Token));
        }
        await Task.WhenAny(tasks).ConfigureAwait(false);
        pair.Cancel();
        await Task.WhenAll(tasks).ConfigureAwait(false);
    }
}
