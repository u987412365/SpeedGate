using System.Diagnostics;

namespace SpeedGate.Network;

// Windows에서 Stopwatch와 ETW 타임스탬프는 같은 QPC 시간축을 사용한다.
internal sealed class SampleTimeline(long start)
{
    private sealed record Interval(long Start, long End, DateTime Time, AdapterDelta[] Adapters, TrafficMeter Meter);

    private readonly object _gate = new();
    private readonly Queue<Interval> _closed = new();
    private long _start = start;
    private TrafficMeter _current = new();
    private long _late;
    private long _lastLost;

    public void Record(int id, ReadOnlySpan<byte> header, DateTime time, long qpc)
    {
        lock (_gate)
        {
            if (qpc >= _start)
            {
                _current.Record(id, header, time);
                return;
            }

            foreach (var interval in _closed)
            {
                if (qpc >= interval.Start && qpc < interval.End)
                {
                    interval.Meter.Record(id, header, time);
                    return;
                }
            }
            _late++;
        }
    }

    public Sample? Advance(AdapterDelta[] adapters, string? warning, long lost,
        Func<int, DateTime, string?> resolve, long? boundary = null)
    {
        Interval ready;
        long late;
        lock (_gate)
        {
            long end = boundary ?? Stopwatch.GetTimestamp();
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(end, _start);
            _closed.Enqueue(new Interval(_start, end, DateTime.Now, adapters, _current));
            _current = new TrafficMeter();
            _start = end;

            // 최근 두 구간은 ETW 버퍼에서 늦게 전달되는 이벤트를 위해 열어 둔다.
            if (_closed.Count <= 2)
            {
                return null;
            }
            ready = _closed.Dequeue();
            late = _late;
            _late = 0;
        }

        var (rows, overflow) = ready.Meter.Drain(resolve);
        if (overflow)
        {
            warning ??= "활성 PID가 너무 많아 일부 측정값이 누락됐습니다.";
        }
        if (lost < 0)
        {
            warning ??= "ETW 손실 횟수를 확인할 수 없습니다.";
        }
        else
        {
            long newlyLost = Math.Max(0, lost - _lastLost);
            _lastLost = lost;
            if (late > 0 || newlyLost > 0)
            {
                var reasons = new List<string>();
                if (late > 0)
                {
                    reasons.Add($"마감 후 도착 {late:N0}건");
                }
                if (newlyLost > 0)
                {
                    reasons.Add($"ETW 손실 {newlyLost:N0}건");
                }
                warning ??= $"최근 측정 누락 · {string.Join(" · ", reasons)}";
            }
        }
        return new Sample(ready.Time, Stopwatch.GetElapsedTime(ready.Start, ready.End),
            ready.Adapters, rows, warning);
    }
}
