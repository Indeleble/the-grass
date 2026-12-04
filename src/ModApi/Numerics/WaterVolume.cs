using System;

namespace TheGrass.ModApi.Numerics;

/// <summary>Exact volume of water, in the unit fixed by ADR-0001.</summary>
public readonly record struct WaterVolume(long TenthsOfLitre)
{
    public Volume ToVolume() => throw new NotImplementedException();

    public static WaterVolume operator +(WaterVolume left, WaterVolume right) => throw new NotImplementedException();

    public static WaterVolume operator -(WaterVolume left, WaterVolume right) => throw new NotImplementedException();

    public static bool operator <(WaterVolume left, WaterVolume right) => throw new NotImplementedException();

    public static bool operator >(WaterVolume left, WaterVolume right) => throw new NotImplementedException();

    public static bool operator <=(WaterVolume left, WaterVolume right) => throw new NotImplementedException();

    public static bool operator >=(WaterVolume left, WaterVolume right) => throw new NotImplementedException();
}
