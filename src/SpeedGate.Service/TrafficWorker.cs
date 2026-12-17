using SpeedGate.Contracts;
using SpeedGate.Network;

namespace SpeedGate.Service;

public sealed class TrafficWorker(Action<TrafficSnapshot> publish) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var monitor = new NetworkMonitor();
        await foreach (var sample in monitor.ReadAsync(stoppingToken))
        {
            decimal Rate(long bytes) => TrafficRate.Mbps(bytes, sample.Elapsed);
            var rows = sample.Processes.Select(row => new ProcessRate(row.Pid, row.Name,
                Rate(row.Traffic.Received), Rate(row.Traffic.Sent))).ToArray();
            publish(new TrafficSnapshot(DateTime.Now,
                sample.Adapters is { } down ? Rate(down.Received) : null,
                sample.Adapters is { } up ? Rate(up.Sent) : null, rows, sample.Warning));
        }
    }
}
