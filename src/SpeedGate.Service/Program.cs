using SpeedGate.Service;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService(provider =>
{
    var log = provider.GetRequiredService<ILogger<TrafficWorker>>();
    return new TrafficWorker(snapshot => log.LogInformation(
        "활성 PID {Count} · {Status}", snapshot.Processes.Count, snapshot.Warning ?? "측정 중"));
});
using var host = builder.Build();
await host.RunAsync();
