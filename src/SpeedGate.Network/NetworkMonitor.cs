using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;

namespace SpeedGate.Network;

public sealed record Sample(TimeSpan Elapsed, Bytes? Adapters, Measurement[] Processes, string? Warning);

public sealed class NetworkMonitor
{
    private static readonly Guid Provider = new("7dd42a49-5329-4832-8dfd-43d979153a88");
    private readonly TrafficMeter _meter = new();
    private volatile string? _warning = "프로세스 측정을 준비하고 있습니다.";

    public async IAsyncEnumerable<Sample> ReadAsync([EnumeratorCancellation] CancellationToken token)
    {
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(token);
        var adapters = new AdapterMeter();
        adapters.Sample();
        long last = Stopwatch.GetTimestamp();
        var listener = Task.Factory.StartNew(() => Listen(lifetime.Token), CancellationToken.None,
            TaskCreationOptions.LongRunning, TaskScheduler.Default);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            while (await timer.WaitForNextTickAsync(token))
            {
                var totals = adapters.Sample();
                long now = Stopwatch.GetTimestamp();
                var (rows, overflow) = _meter.Drain(TrafficMeter.Resolve);
                yield return new Sample(Stopwatch.GetElapsedTime(last, now), totals, rows,
                    overflow ? "활성 PID가 너무 많아 일부 측정값이 누락됐습니다." : _warning);
                last = now;
            }
        }
        finally
        {
            await lifetime.CancelAsync();
            await listener;
        }
    }

    private void Listen(CancellationToken token)
    {
        try
        {
            using var session = new TraceEventSession($"SpeedGate-{Environment.ProcessId}-{Guid.NewGuid():N}",
                TraceEventSessionOptions.NoRestartOnCreate);
            var header = new byte[8];
            var source = session.Source;
            source.AllEvents += data =>
            {
                if (data.ProviderGuid == Provider && data.Version == 0 && data.EventDataLength >= header.Length)
                {
                    data.EventData(header, 0, 0, header.Length);
                    _meter.Record((int)data.ID, header, data.TimeStamp);
                }
            };
            session.EnableProvider(Provider, TraceEventLevel.Informational);
            using var stop = token.Register(() => session.Stop(noThrow: true));
            _warning = null;
            source.Process();
            if (!token.IsCancellationRequested)
            {
                _warning = "ETW 세션이 종료됐습니다. 앱을 다시 실행하세요.";
            }
        }
        catch (Exception ex)
        {
            _warning = ex is UnauthorizedAccessException || ex.HResult == unchecked((int)0x80070005)
                || TraceEventSession.IsElevated() == false
                ? "프로세스별 속도를 보려면 앱을 닫고 관리자 권한으로 다시 실행하세요."
                : $"ETW 수집 실패 (0x{ex.HResult:X8}) · 어댑터 속도만 표시합니다.";
        }
    }
}
