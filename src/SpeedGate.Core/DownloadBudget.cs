namespace SpeedGate.Core;

/// <summary>연결 전체가 공유하는 전송 일정. 유휴 시간에 쌓이는 여유분은 20ms로 제한한다.</summary>
public sealed class DownloadBudget
{
    private const double BytesPerSecond = 50_000_000 / 8d;
    private double _next;

    public TimeSpan Reserve(int bytes, TimeSpan elapsed)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
        double now = elapsed.TotalSeconds;
        _next = Math.Max(_next, now - 0.020) + bytes / BytesPerSecond;
        return TimeSpan.FromSeconds(Math.Max(0, _next - now));
    }
}
