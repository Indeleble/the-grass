using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>An exact amount of work in milliseconds, so that splitting a cut never changes it (F3).</summary>
public readonly record struct ExactWork
{
    // Stored shifted so that the zeroed memory of default(ExactWork) reads as no work.
    private readonly Int128 _denominatorMinusOne;

    public ExactWork(Int128 numerator, Int128 denominator)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(numerator);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(denominator);

        var divisor = GreatestCommonDivisor(numerator, denominator);
        Numerator = numerator / divisor;
        _denominatorMinusOne = (denominator / divisor) - 1;
    }

    private Int128 Numerator { get; }

    private Int128 Denominator => _denominatorMinusOne + 1;

    public static ExactWork operator +(ExactWork left, ExactWork right) => new(
        checked((left.Numerator * right.Denominator) + (right.Numerator * left.Denominator)),
        checked(left.Denominator * right.Denominator));

    /// <summary>The whole milliseconds of the work. Round a sum once, not each of its parts.</summary>
    public Duration ToDuration() => new(checked((long)(Numerator / Denominator)));

    private static Int128 GreatestCommonDivisor(Int128 first, Int128 second)
    {
        while (second != 0)
        {
            (first, second) = (second, first % second);
        }

        return first;
    }
}
