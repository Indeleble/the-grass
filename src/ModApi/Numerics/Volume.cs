using System;

namespace TheGrass.ModApi.Numerics;

/// <summary>Exact volume of solids and bulk goods (ADR-0004).</summary>
public readonly record struct Volume(long CubicCentimetres) : IComparable<Volume>
{
    public int CompareTo(Volume other) => CubicCentimetres.CompareTo(other.CubicCentimetres);

    public static Volume operator +(Volume left, Volume right) =>
        new(checked(left.CubicCentimetres + right.CubicCentimetres));

    public static Volume operator -(Volume left, Volume right) =>
        new(checked(left.CubicCentimetres - right.CubicCentimetres));

    public static bool operator <(Volume left, Volume right) => left.CubicCentimetres < right.CubicCentimetres;

    public static bool operator >(Volume left, Volume right) => left.CubicCentimetres > right.CubicCentimetres;

    public static bool operator <=(Volume left, Volume right) => left.CubicCentimetres <= right.CubicCentimetres;

    public static bool operator >=(Volume left, Volume right) => left.CubicCentimetres >= right.CubicCentimetres;
}
