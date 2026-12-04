using System;

namespace TheGrass.ModApi.Numerics;

/// <summary>
/// Hands out whole units of amount times factor and keeps the remainder (ADR-0004). It is a mutable
/// struct: stored in a <c>readonly</c> field or returned by a property, <see cref="Take"/> acts on a
/// copy and the remainder is lost.
/// </summary>
public struct RationalAccumulator
{
    /// <summary>
    /// Rebuilds an accumulator from a remainder previously read. The remainder must be below the
    /// factor's denominator, except with a zero factor: a pause keeps a remainder left by another
    /// factor, so any non-negative one is accepted.
    /// </summary>
    public RationalAccumulator(long remainder, Ratio factor)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(remainder);
        if (factor.Numerator != 0)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(remainder, factor.Denominator);
        }

        Remainder = remainder;
    }

    /// <summary>Pending fraction, in parts of the factor's denominator. Part of the owner's state.</summary>
    public long Remainder { get; private set; }

    /// <summary>
    /// Returns the whole units owed after one act. A zero factor delivers nothing and keeps the
    /// remainder. Any other factor needs the remainder to be below its denominator: the remainder is
    /// then read in parts of the new denominator, so a change of factor shifts less than one unit.
    /// </summary>
    public long Take(long amount, Ratio factor)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        ArgumentOutOfRangeException.ThrowIfNegative(factor.Numerator, nameof(factor));

        if (factor.Numerator == 0)
        {
            return 0;
        }

        // A remainder of a whole denominator or more would turn into units that nobody owes.
        if (Remainder >= factor.Denominator)
        {
            throw new ArgumentOutOfRangeException(
                nameof(factor),
                factor,
                $"The pending remainder {Remainder} is not below the denominator {factor.Denominator} of the new factor.");
        }

        // The product of two longs plus a remainder always fits in an Int128.
        Int128 total = ((Int128)amount * factor.Numerator) + Remainder;
        (Int128 whole, Int128 rest) = Int128.DivRem(total, factor.Denominator);

        // Convert before assigning so that a rejected act leaves the remainder untouched.
        long delivered = checked((long)whole);
        Remainder = (long)rest;
        return delivered;
    }
}
