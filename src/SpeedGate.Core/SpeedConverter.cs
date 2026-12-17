namespace SpeedGate.Core;

public enum SpeedUnit
{
    BitsPerSecond,
    KilobitsPerSecond,
    MegabitsPerSecond,
    GigabitsPerSecond,
    BytesPerSecond,
    KilobytesPerSecond,
    MegabytesPerSecond,
    GigabytesPerSecond
}

public static class SpeedConverter
{
    public static decimal Convert(decimal value, SpeedUnit from, SpeedUnit to)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        var source = BitsPerUnit(from, nameof(from));
        var target = BitsPerUnit(to, nameof(to));

        // 모든 SI 단위 쌍은 큰 계수가 작은 계수의 정수배다.
        // 비율을 먼저 구하면 중간 bps 값의 오버플로를 피할 수 있다.
        return source >= target
            ? value * (source / target)
            : value / (target / source);
    }

    private static decimal BitsPerUnit(SpeedUnit unit, string parameterName) => unit switch
    {
        SpeedUnit.BitsPerSecond => 1m,
        SpeedUnit.KilobitsPerSecond => 1_000m,
        SpeedUnit.MegabitsPerSecond => 1_000_000m,
        SpeedUnit.GigabitsPerSecond => 1_000_000_000m,
        SpeedUnit.BytesPerSecond => 8m,
        SpeedUnit.KilobytesPerSecond => 8_000m,
        SpeedUnit.MegabytesPerSecond => 8_000_000m,
        SpeedUnit.GigabytesPerSecond => 8_000_000_000m,
        _ => throw new ArgumentOutOfRangeException(parameterName, unit, "지원하지 않는 속도 단위입니다.")
    };
}
