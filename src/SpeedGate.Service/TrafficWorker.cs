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
            var adapters = sample.Adapters.Select(adapter => new AdapterRate(adapter.Id, adapter.Name,
                Rate(adapter.Traffic.Received), Rate(adapter.Traffic.Sent))).ToArray();
            publish(new TrafficSnapshot(sample.EndTime, adapters, rows, sample.Warning));
        }
    }
}
