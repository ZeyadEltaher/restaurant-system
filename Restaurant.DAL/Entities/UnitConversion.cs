namespace Restaurant.DAL.Entities;

public static class UnitConversion
{
    public const long Scale = InventoryPrecision.QuantityScale;

    public static long ToBaseUnits(long quantity, long conversionFactor)
    {
        ValidateFactor(conversionFactor);

        return DivideRoundedChecked(
            (Int128)quantity * conversionFactor,
            Scale);
    }

    public static long FromBaseUnits(long baseQuantity, long conversionFactor)
    {
        ValidateFactor(conversionFactor);

        return DivideRoundedChecked(
            (Int128)baseQuantity * Scale,
            conversionFactor);
    }

    private static void ValidateFactor(long conversionFactor)
    {
        if (conversionFactor <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(conversionFactor),
                "Conversion factor must be greater than zero.");
        }
    }

    private static long DivideRoundedChecked(
        Int128 numerator,
        long denominator)
    {
        var quotient = numerator / denominator;
        var remainder = numerator % denominator;

        var absoluteRemainder = remainder < 0
            ? -remainder
            : remainder;

        if (absoluteRemainder * 2 >= denominator)
        {
            quotient += numerator >= 0 ? 1 : -1;
        }

        if (quotient > long.MaxValue || quotient < long.MinValue)
        {
            throw new OverflowException(
                "The converted quantity exceeds the supported range.");
        }

        return (long)quotient;
    }
}
