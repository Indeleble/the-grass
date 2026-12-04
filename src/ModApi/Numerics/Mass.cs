using System;

namespace TheGrass.ModApi.Numerics;

/// <summary>Exact mass (ADR-0004).</summary>
public readonly record struct Mass(long Grams)
{
    public static Mass operator +(Mass left, Mass right) => throw new NotImplementedException();

    public static Mass operator -(Mass left, Mass right) => throw new NotImplementedException();

    public static bool operator <(Mass left, Mass right) => throw new NotImplementedException();

    public static bool operator >(Mass left, Mass right) => throw new NotImplementedException();

    public static bool operator <=(Mass left, Mass right) => throw new NotImplementedException();

    public static bool operator >=(Mass left, Mass right) => throw new NotImplementedException();
}
