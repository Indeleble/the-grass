using System;

namespace TheGrass.ModApi.Numerics;

/// <summary>Hands out whole units of amount times factor and keeps the remainder (ADR-0004).</summary>
public struct RationalAccumulator
{
    /// <summary>Rebuilds an accumulator from a remainder previously read with this factor.</summary>
    public RationalAccumulator(long remainder, Ratio factor)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(remainder);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(remainder, factor.Denominator);

        Remainder = remainder;
    }

    /// <summary>Pending fraction, in parts of the factor's denominator. Part of the owner's state.</summary>
    public long Remainder { get; private set; }

    /// <summary>
    /// Returns the whole units owed after one act. Every act of a series must use the same factor.
    /// </summary>
    public long Take(long amount, Ratio factor)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        ArgumentOutOfRangeException.ThrowIfNegative(factor.Numerator, nameof(factor));

        // The product of two longs plus a remainder always fits in an Int128.
        Int128 total = ((Int128)amount * factor.Numerator) + Remainder;
        (Int128 whole, Int128 rest) = Int128.DivRem(total, factor.Denominator);

        // Convert before assigning so that a rejected act leaves the remainder untouched.
        long delivered = checked((long)whole);
        Remainder = (long)rest;
        return delivered;
    }
}
