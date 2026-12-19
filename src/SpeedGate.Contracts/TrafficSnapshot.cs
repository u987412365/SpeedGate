namespace SpeedGate.Contracts;

public sealed record ProcessRate(int Pid, string Name, decimal DownloadMbps, decimal UploadMbps, DateTime Observed, bool CanLimit);

public sealed record AdapterRate(string Id, string Name, decimal DownloadMbps, decimal UploadMbps);

public sealed record TrafficSnapshot(
    DateTime SampleTime,
    IReadOnlyList<AdapterRate> Adapters,
    IReadOnlyList<ProcessRate> Processes,
    string? Warning);
