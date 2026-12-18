using Microsoft.Extensions.Hosting;
using SpeedGate.Core;
using SpeedGate.Contracts;
using SpeedGate.Network;

namespace SpeedGate.Service;

public sealed class TrafficWorker(Action<TrafficSnapshot> publish) : BackgroundService
{
    private readonly CancellationTokenSource _shutdown = new();
    private readonly List<Task<string>> _limits = [];

    // 시작 및 종료 요청은 Desktop 디스패처에서 직렬화한다.
    public Task<string> LimitAsync(ProcessRate[] targets, Func<RateLimits> limits,
        IProgress<string> progress, CancellationToken cancel)
    {
        _limits.RemoveAll(task => task.IsCompleted);
        if (_shutdown.IsCancellationRequested || targets.Length == 0 || _limits.Count >= 4)
        {
            return Task.FromResult("이미 적용 중이거나 동시 제한 수를 초과했습니다.");
        }
        var shutdown = _shutdown.Token;
        var task = Task.Run(async () =>
        {
            using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(shutdown, cancel);
            return await ProcessLimiter.RunAsync(targets.ToDictionary(t => t.Pid, t => t.Observed), targets[0].Name, limits,
                progress.Report, lifetime.Token);
        });
        _limits.Add(task);
        return task;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _shutdown.Cancel();
        var monitor = base.StopAsync(cancellationToken);
        if (_limits.Count > 0)
        {
            await Task.WhenAny(Task.WhenAll(_limits), Task.Delay(Timeout.Infinite, cancellationToken)).ConfigureAwait(false);
        }
        await monitor.ConfigureAwait(false);
    }

    public override void Dispose()
    {
        _shutdown.Cancel();
        base.Dispose();
        _shutdown.Dispose();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var monitor = new NetworkMonitor();
        await foreach (var sample in monitor.ReadAsync(stoppingToken))
        {
            decimal Rate(long bytes) => TrafficRate.Mbps(bytes, sample.Elapsed);
            var rows = sample.Processes.Select(row => new ProcessRate(row.Pid, row.Name,
                Rate(row.Traffic.Received), Rate(row.Traffic.Sent), sample.EndTime,
                ProcessLimiter.CanLimit(row.Pid, row.Name, sample.EndTime))).ToArray();
            var adapters = sample.Adapters.Select(adapter => new AdapterRate(adapter.Id, adapter.Name,
                Rate(adapter.Traffic.Received), Rate(adapter.Traffic.Sent))).ToArray();
            publish(new TrafficSnapshot(sample.EndTime, adapters, rows, sample.Warning));
        }
    }
}
