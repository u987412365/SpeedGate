using SpeedGate.Contracts;
using SpeedGate.Network;

namespace SpeedGate.Service;

public sealed class TrafficWorker(Action<TrafficSnapshot> publish) : BackgroundService
{
    private readonly CancellationTokenSource _shutdown = new();
    private Task<string>? _limit;

    public Task<string> LimitXboxAsync(IProgress<string> progress, CancellationToken cancel)
    {
        if (_shutdown.IsCancellationRequested || _limit is { IsCompleted: false })
        {
            return Task.FromResult("제한 상태가 변경 중입니다.");
        }
        _limit = Task.Run(async () =>
        {
            using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(_shutdown.Token, cancel);
            return await XboxLimiter.RunAsync(progress.Report, lifetime.Token);
        });
        return _limit;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _shutdown.Cancel();
        var monitor = base.StopAsync(cancellationToken);
        if (_limit != null)
        {
            await Task.WhenAny(_limit, Task.Delay(Timeout.Infinite, cancellationToken)).ConfigureAwait(false);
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
                Rate(row.Traffic.Received), Rate(row.Traffic.Sent))).ToArray();
            var adapters = sample.Adapters.Select(adapter => new AdapterRate(adapter.Id, adapter.Name,
                Rate(adapter.Traffic.Received), Rate(adapter.Traffic.Sent))).ToArray();
            publish(new TrafficSnapshot(sample.EndTime, adapters, rows, sample.Warning));
        }
    }
}
