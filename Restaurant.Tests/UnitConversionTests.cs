using Restaurant.DAL.Entities;

namespace Restaurant.Tests;

public class UnitConversionTests
{
    [Fact]
    public void ToBaseUnits_ShouldConvertQuantityCorrectly()
    {
        var result = UnitConversion.ToBaseUnits(
            3_000_000,
            500_000);

        Assert.Equal(1_500_000, result);
    }

    [Fact]
    public void FromBaseUnits_ShouldConvertQuantityCorrectly()
    {
        var result = UnitConversion.FromBaseUnits(
            1_500_000,
            500_000);

        Assert.Equal(3_000_000, result);
    }

    [Theory]
    [InlineData(1, 500_000, 1)]
    [InlineData(-1, 500_000, -1)]
    [InlineData(3, 500_000, 2)]
    [InlineData(-3, 500_000, -2)]
    public void ToBaseUnits_ShouldRoundMidpointAwayFromZero(
        long quantity,
        long conversionFactor,
        long expected)
    {
        var result = UnitConversion.ToBaseUnits(
            quantity,
            conversionFactor);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(1, 2_000_000, 1)]
    [InlineData(-1, 2_000_000, -1)]
    [InlineData(3, 2_000_000, 2)]
    [InlineData(-3, 2_000_000, -2)]
    public void FromBaseUnits_ShouldRoundMidpointAwayFromZero(
        long baseQuantity,
        long conversionFactor,
        long expected)
    {
        var result = UnitConversion.FromBaseUnits(
            baseQuantity,
            conversionFactor);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ToBaseUnits_ShouldRejectInvalidConversionFactor(
        long conversionFactor)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => UnitConversion.ToBaseUnits(1, conversionFactor));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void FromBaseUnits_ShouldRejectInvalidConversionFactor(
        long conversionFactor)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => UnitConversion.FromBaseUnits(1, conversionFactor));
    }

    [Fact]
    public void ToBaseUnits_ShouldThrowWhenResultExceedsLongRange()
    {
        Assert.Throws<OverflowException>(
            () => UnitConversion.ToBaseUnits(
                long.MaxValue,
                long.MaxValue));
    }

    [Fact]
    public void FromBaseUnits_ShouldThrowWhenResultExceedsLongRange()
    {
        Assert.Throws<OverflowException>(
            () => UnitConversion.FromBaseUnits(
                long.MaxValue,
                1));
    }
}
