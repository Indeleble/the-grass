using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>A face of retaining wall of one material.</summary>
public readonly record struct WallFace(string ResourceId, long AreaCm2);

/// <summary>The geometry and the material of a retaining wall (terraforming, F5).</summary>
/// <remarks>Heights are differences of level, in units of elevation.</remarks>
public static class WallMaterial
{
    /// <summary>The height of the wall that holds a drop: the drop, up to what the material holds.</summary>
    public static int HeightUnits(WallMaterialParameters material, int dropUnits) =>
        throw new NotImplementedException();

    /// <summary>The face of a straight length of wall of one height.</summary>
    public static long FaceAreaCm2(int lengthMm, int heightUnits) => throw new NotImplementedException();

    public static Volume MaterialFor(WallMaterialParameters material, long areaCm2) =>
        throw new NotImplementedException();
}
