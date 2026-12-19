using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;

namespace SpeedGate.Network;

public sealed record Sample(DateTime EndTime, TimeSpan Elapsed, AdapterDelta[] Adapters, Measurement[] Processes, string? Warning);

public sealed class NetworkMonitor
{
    private static readonly Guid Provider = new("7dd42a49-5329-4832-8dfd-43d979153a88");
    private volatile TraceEventSession? _session;
    private volatile string? _warning = "프로세스 측정을 준비하고 있습니다.";

    public async IAsyncEnumerable<Sample> ReadAsync([EnumeratorCancellation] CancellationToken token)
    {
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(token);
        var adapters = new AdapterMeter();
        adapters.Sample();
        var timeline = new SampleTimeline(Stopwatch.GetTimestamp());
        var listener = Task.Factory.StartNew(() => Listen(timeline, lifetime.Token), CancellationToken.None,
            TaskCreationOptions.LongRunning, TaskScheduler.Default);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            while (await timer.WaitForNextTickAsync(token))
            {
                var sample = timeline.Advance(adapters.Sample(), _warning,
                    ReadLostCount(), TrafficMeter.Resolve);
                if (sample is not null)
                {
                    yield return sample;
                }
            }
        }
        finally
        {
            await lifetime.CancelAsync();
            await listener;
        }
    }

    private long ReadLostCount()
    {
        try
        {
            return _session?.EventsLost ?? 0;
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException
            or UnauthorizedAccessException or ObjectDisposedException or System.IO.IOException)
        {
            // 종료와 조회가 겹쳐도 수집 자체를 중단하지 않는다.
            return -1;
        }
    }

    private void Listen(SampleTimeline timeline, CancellationToken token)
    {
        try
        {
            using var session = new TraceEventSession($"SpeedGate-{Environment.ProcessId}-{Guid.NewGuid():N}",
                TraceEventSessionOptions.NoRestartOnCreate);
            var header = new byte[8];
            var source = session.Source;
            source.AllEvents += data =>
            {
                if (data.ProviderGuid == Provider && data.Version == 0 && data.EventDataLength >= header.Length
                    && TrafficMeter.IsTransfer((int)data.ID))
                {
                    data.EventData(header, 0, 0, header.Length);
                    // 세션 상대 시간 대신 어댑터 경계(Stopwatch)와 동일한 절대 QPC 틱이 필요하다.
#pragma warning disable CS0618
                    timeline.Record((int)data.ID, header, data.TimeStamp, data.TimeStampQPC);
#pragma warning restore CS0618
                }
            };
            session.EnableProvider(Provider, TraceEventLevel.Informational);
            using var stop = token.Register(() => session.Stop(noThrow: true));
            _session = session;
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
        finally
        {
            _session = null;
        }
    }
}
