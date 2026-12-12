using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>A face of retaining wall of one material.</summary>
public readonly record struct WallFace(string ResourceId, long AreaCm2);

/// <summary>The geometry and the material of a retaining wall (terraforming, F5).</summary>
/// <remarks>Heights are differences of level, in units of elevation.</remarks>
public static class WallMaterial
{
    // Millimetres times units of 0.1 mm per square centimetre.
    private const int MmUnitsPerCm2 = 1_000;

    // Cubic centimetres in a square centimetre of face one metre thick.
    private const int Cm3PerCm2M = 100;

    /// <summary>The height of the wall that holds a drop: the drop, up to what the material holds.</summary>
    public static int HeightUnits(WallMaterialParameters material, int dropUnits)
    {
        ArgumentNullException.ThrowIfNull(material);
        var maximum = DetMath.ToInt64Checked(Math.Round(material.MaxWallHeightM * Elevation.UnitsPerMetre));
        return (int)Math.Min(dropUnits, maximum);
    }

    /// <summary>The face of a straight length of wall of one height.</summary>
    public static long FaceAreaCm2(int lengthMm, int heightUnits) => (long)lengthMm * heightUnits / MmUnitsPerCm2;

    public static Volume MaterialFor(WallMaterialParameters material, long areaCm2)
    {
        ArgumentNullException.ThrowIfNull(material);
        return new Volume(material.MaterialPerM2M3.FloorOf(checked(areaCm2 * Cm3PerCm2M)));
    }
}
