using System;

namespace TheGrass.Simulation.Numerics;

/// <summary>Exact fraction of two <see cref="long"/> values (ADR-0004).</summary>
public readonly record struct Ratio
{
    public Ratio(long numerator, long denominator)
    {
        throw new NotImplementedException();
    }

    public long Numerator { get; }

    public long Denominator { get; }

    public static Ratio ParseDecimal(ReadOnlySpan<char> text)
    {
        throw new NotImplementedException();
    }

    public long FloorOf(long amount)
    {
        throw new NotImplementedException();
    }
}
