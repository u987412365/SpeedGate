using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using SpeedGate.Core;

[assembly: InternalsVisibleTo("SpeedGate.Network.Tests")]

namespace SpeedGate.Network;

public readonly record struct Bytes(long Received, long Sent);
public sealed record Measurement(int Pid, string Name, Bytes Traffic);

internal sealed class TrafficMeter
{
    private const int Limit = 4096;
    private readonly object _gate = new();
    private Dictionary<int, (Bytes Traffic, DateTime First)> _pending = [];
    private bool _overflow;

    internal static bool IsTransfer(int id) => id is 10 or 11 or 26 or 27 or 42 or 43 or 58 or 59;

    // Microsoft-Windows-Kernel-Network v0. PID와 전송 크기만 읽는다.
    public void Record(int eventId, ReadOnlySpan<byte> header, DateTime timestamp)
    {
        if (header.Length < 8 || !IsTransfer(eventId))
        {
            return;
        }

        int pid = Math.Max(0, BinaryPrimitives.ReadInt32LittleEndian(header));
        uint size = BinaryPrimitives.ReadUInt32LittleEndian(header[4..]);
        if (size == 0)
        {
            return;
        }

        lock (_gate)
        {
            if (!_pending.TryGetValue(pid, out var item))
            {
                if (_pending.Count >= Limit)
                {
                    _overflow = true;
                    return;
                }
                item.First = timestamp;
            }

            var bytes = item.Traffic;
            _pending[pid] = (eventId % 2 == 1
                ? bytes with { Received = bytes.Received + size }
                : bytes with { Sent = bytes.Sent + size }, item.First < timestamp ? item.First : timestamp);
        }
    }

    public (Measurement[] Rows, bool Overflow) Drain(Func<int, DateTime, string?> resolve)
    {
        Dictionary<int, (Bytes Traffic, DateTime First)> batch;
        bool overflow;
        lock (_gate)
        {
            batch = _pending;
            _pending = [];
            overflow = _overflow;
            _overflow = false;
        }

        var rows = batch.Select(p => new Measurement(p.Key,
                p.Key == 0 ? "식별 불가" : resolve(p.Key, p.Value.First) ?? "식별 불가", p.Value.Traffic))
            .OrderByDescending(p => p.Traffic.Received + p.Traffic.Sent)
            .ThenBy(p => p.Pid).ToArray();
        return (rows, overflow);
    }

    internal static string? Resolve(int pid, DateTime first)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            if (process.StartTime.ToUniversalTime() > first.ToUniversalTime())
            {
                return null;
            }
            return process.ProcessName;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException
            or System.ComponentModel.Win32Exception or NotSupportedException)
        {
            return null;
        }
    }
}

public static class TrafficRate
{
    public static decimal Mbps(long bytes, TimeSpan elapsed)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(elapsed, TimeSpan.Zero);
        return SpeedConverter.Convert(bytes, SpeedUnit.BytesPerSecond, SpeedUnit.MegabitsPerSecond)
            * TimeSpan.TicksPerSecond / elapsed.Ticks;
    }
}
