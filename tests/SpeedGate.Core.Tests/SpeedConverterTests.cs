using Xunit;
using static SpeedGate.Core.SpeedUnit;

namespace SpeedGate.Core.Tests;

public class SpeedConverterTests
{
    [Theory]
    [InlineData(100, MegabitsPerSecond, MegabytesPerSecond, 12.5)]
    [InlineData(50, MegabitsPerSecond, MegabytesPerSecond, 6.25)]
    [InlineData(6000, KilobytesPerSecond, MegabitsPerSecond, 48)]
    [InlineData(1, MegabytesPerSecond, MegabitsPerSecond, 8)]
    [InlineData(1000, MegabitsPerSecond, GigabitsPerSecond, 1)]
    [InlineData(0, MegabitsPerSecond, MegabytesPerSecond, 0)]
    [InlineData(1, KilobitsPerSecond, BytesPerSecond, 125)]
    [InlineData(1, GigabytesPerSecond, BitsPerSecond, 8_000_000_000L)]
    public void ConvertsSiRates(decimal value, SpeedUnit from, SpeedUnit to, decimal expected)
    {
        Assert.Equal(expected, SpeedConverter.Convert(value, from, to));
    }

    [Fact]
    public void PreservesFractionAcrossLargestScaleDifference()
    {
        var rate = SpeedConverter.Convert(0.1m, BitsPerSecond, GigabytesPerSecond);
        Assert.Equal(0.0000000000125m, rate);
        Assert.Equal(0.1m, SpeedConverter.Convert(rate, GigabytesPerSecond, BitsPerSecond));
    }

    [Fact]
    public void RoundsBelowDecimalResolutionToZero()
    {
        Assert.Equal(0m, SpeedConverter.Convert(1e-28m, BitsPerSecond, BytesPerSecond));
    }

    [Fact]
    public void AvoidsIntermediateOverflow()
    {
        Assert.Equal(decimal.MaxValue, SpeedConverter.Convert(decimal.MaxValue, GigabytesPerSecond, GigabytesPerSecond));
        Assert.Equal(decimal.MaxValue / 8m, SpeedConverter.Convert(decimal.MaxValue, MegabitsPerSecond, MegabytesPerSecond));
    }

    [Fact]
    public void RejectsUnrepresentableResult()
    {
        Assert.Throws<OverflowException>(() => SpeedConverter.Convert(decimal.MaxValue, BytesPerSecond, BitsPerSecond));
    }

    [Fact]
    public void RejectsNegativeRate()
    {
        Assert.Throws<ArgumentOutOfRangeException>("value", () => SpeedConverter.Convert(-0.1m, BitsPerSecond, BitsPerSecond));
    }

    [Theory]
    [InlineData((SpeedUnit)(-1), BitsPerSecond, "from")]
    [InlineData(BytesPerSecond, (SpeedUnit)99, "to")]
    public void RejectsUnknownUnitsEvenForZero(SpeedUnit from, SpeedUnit to, string parameter)
    {
        Assert.Throws<ArgumentOutOfRangeException>(parameter, () => SpeedConverter.Convert(0m, from, to));
    }
}
