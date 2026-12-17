namespace SpeedGate.Contracts;

public sealed record ProcessRate(int Pid, string Name, decimal DownloadMbps, decimal UploadMbps);

public sealed record TrafficSnapshot(
    DateTime SampleTime,
    decimal? AdapterDownloadMbps,
    decimal? AdapterUploadMbps,
    IReadOnlyList<ProcessRate> Processes,
    string? Warning);
