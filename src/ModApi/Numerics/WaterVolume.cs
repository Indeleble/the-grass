using System;

namespace TheGrass.ModApi.Numerics;

/// <summary>Exact volume of water, in the unit fixed by ADR-0001.</summary>
public readonly record struct WaterVolume(long TenthsOfLitre) : IComparable<WaterVolume>
{
    // Universal constant: 0.1 L is 100 cm3, so it is not balance data.
    private const long CubicCentimetresPerTenthOfLitre = 100;

    public int CompareTo(WaterVolume other) => TenthsOfLitre.CompareTo(other.TenthsOfLitre);

    public Volume ToVolume() => new(checked(TenthsOfLitre * CubicCentimetresPerTenthOfLitre));

    public static WaterVolume operator +(WaterVolume left, WaterVolume right) =>
        new(checked(left.TenthsOfLitre + right.TenthsOfLitre));

    public static WaterVolume operator -(WaterVolume left, WaterVolume right) =>
        new(checked(left.TenthsOfLitre - right.TenthsOfLitre));

    public static bool operator <(WaterVolume left, WaterVolume right) => left.TenthsOfLitre < right.TenthsOfLitre;

    public static bool operator >(WaterVolume left, WaterVolume right) => left.TenthsOfLitre > right.TenthsOfLitre;

    public static bool operator <=(WaterVolume left, WaterVolume right) => left.TenthsOfLitre <= right.TenthsOfLitre;

    public static bool operator >=(WaterVolume left, WaterVolume right) => left.TenthsOfLitre >= right.TenthsOfLitre;
}
