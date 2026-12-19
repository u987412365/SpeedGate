namespace SpeedGate.Core;

/// <summary>연결 전체가 공유하는 전송 일정. 유휴 시간에 쌓이는 여유분은 20ms로 제한한다.</summary>
public sealed class RateBudget
{
    private readonly double _bytesPerSecond;

    public RateBudget(decimal mbps = 50)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(mbps, 1m);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(mbps, 1000m);
        _bytesPerSecond = (double)mbps * 125_000;
    }

    private double _next;

    public TimeSpan Reserve(int bytes, TimeSpan elapsed)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
        double now = elapsed.TotalSeconds;
        _next = Math.Max(_next, now - 0.020) + bytes / _bytesPerSecond;
        return TimeSpan.FromSeconds(Math.Max(0, _next - now));
    }
}
