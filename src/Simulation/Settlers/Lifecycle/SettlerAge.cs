using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The age of a settler, a function of the counter that is never stored (ciclo-de-vida, F1).</summary>
public static class SettlerAge
{
    // The mean natural year of 365.25 days is 1,461 days every four years: a universal constant, as in Calendar.
    private const long NaturalDaysPerFourYears = 1_461;
    private const long YearsInThatSpan = 4;

    /// <summary>Age in years at <paramref name="counter"/> natural days; a birth after it is an input error.</summary>
    public static Ratio YearsAt(Ratio counter, Ratio birthCounter)
    {
        if (counter < birthCounter)
        {
            throw new ArgumentOutOfRangeException(
                nameof(birthCounter), birthCounter, "The birth cannot come after the counter.");
        }

        // The cross products of longs always fit in 128 bits; the reduced result must fit a Ratio.
        Int128 elapsedNumerator =
            ((Int128)counter.Numerator * birthCounter.Denominator)
            - ((Int128)birthCounter.Numerator * counter.Denominator);
        Int128 elapsedDenominator = (Int128)counter.Denominator * birthCounter.Denominator;
        return Reduced(elapsedNumerator * YearsInThatSpan, elapsedDenominator * NaturalDaysPerFourYears);
    }

    private static Ratio Reduced(Int128 numerator, Int128 denominator)
    {
        var divisor = GreatestCommonDivisor(numerator, denominator);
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
