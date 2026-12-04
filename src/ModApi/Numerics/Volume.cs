using System;

namespace TheGrass.ModApi.Numerics;

/// <summary>Exact volume of solids and bulk goods (ADR-0004).</summary>
public readonly record struct Volume(long CubicCentimetres)
{
    public static Volume operator +(Volume left, Volume right) => throw new NotImplementedException();

    public static Volume operator -(Volume left, Volume right) => throw new NotImplementedException();

    public static bool operator <(Volume left, Volume right) => throw new NotImplementedException();

    public static bool operator >(Volume left, Volume right) => throw new NotImplementedException();

    public static bool operator <=(Volume left, Volume right) => throw new NotImplementedException();

    public static bool operator >=(Volume left, Volume right) => throw new NotImplementedException();
}
