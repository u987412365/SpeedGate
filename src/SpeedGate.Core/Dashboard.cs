using System.Globalization;

namespace SpeedGate.Core;

public static class DisplayRate
{
    public static decimal Convert(decimal mbps, string unit) => unit switch
    {
        "MB/s" => mbps / 8,
        "Kbps" => mbps * 1000,
        "Mbps" => mbps,
        _ => throw new ArgumentOutOfRangeException(nameof(unit))
    };

    public static string Format(decimal? mbps, string unit, bool dashZero = false)
    {
        if (mbps is null || (dashZero && mbps == 0))
        {
            return "—";
        }
        decimal value = Convert(mbps.Value, unit);
        return value is > 0 and < 0.01m ? "< 0.01" : value.ToString("N2", CultureInfo.InvariantCulture);
    }
}

public readonly record struct RatePoint(DateTime Time, decimal Down, decimal Up);

public sealed class TrafficHistory
{
    private readonly Queue<RatePoint> _points = new();
    private string? _adapter;
    private DateTime _last;

    public RatePoint[] Add(string? adapter, RatePoint sample)
    {
        if (adapter != _adapter || sample.Time < _last || adapter == null)
        {
            _points.Clear();
            _adapter = adapter;
            _last = default;
        }
        if (adapter != null && (_points.Count == 0 || sample.Time > _last))
        {
            _last = sample.Time;
            _points.Enqueue(sample);
            while (_points.Count > 61 || sample.Time - _points.Peek().Time > TimeSpan.FromSeconds(60))
            {
                _points.Dequeue();
            }
        }
        return _points.ToArray();
    }
}
