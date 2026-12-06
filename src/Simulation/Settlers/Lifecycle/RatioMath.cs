using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>Exact arithmetic on <see cref="Ratio"/> for the life cycle: no rounding, overflow is an error.</summary>
internal static class RatioMath
{
    internal static Ratio Add(Ratio first, Ratio second) => Reduced(
        ((Int128)first.Numerator * second.Denominator) + ((Int128)second.Numerator * first.Denominator),
        (Int128)first.Denominator * second.Denominator);

    internal static Ratio Subtract(Ratio first, Ratio second) =>
        Add(first, new Ratio(-second.Numerator, second.Denominator));

    internal static Ratio Multiply(Ratio first, Ratio second) => Reduced(
        (Int128)first.Numerator * second.Numerator,
        (Int128)first.Denominator * second.Denominator);

    // The divisor is never zero here: callers divide by table spans and by constants.
    internal static Ratio Divide(Ratio dividend, Ratio divisor) => Reduced(
        (Int128)dividend.Numerator * divisor.Denominator,
        (Int128)dividend.Denominator * divisor.Numerator);

    internal static Ratio Clamp(Ratio value, Ratio min, Ratio max) =>
        value < min ? min : value > max ? max : value;

    private static Ratio Reduced(Int128 numerator, Int128 denominator)
    {
        if (denominator < 0)
        {
            (numerator, denominator) = (-numerator, -denominator);
        }

        var divisor = GreatestCommonDivisor(Int128.Abs(numerator), denominator);
        return new Ratio(checked((long)(numerator / divisor)), checked((long)(denominator / divisor)));
    }

    private static Int128 GreatestCommonDivisor(Int128 first, Int128 second)
    {
        while (second != 0)
        {
            (first, second) = (second, first % second);
        }

        return first;
    }
}
