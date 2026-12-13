using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>A point of a profile: how far along the axis and how high, in tenths of a millimetre.</summary>
public readonly record struct ProfileSample(long DistanceMm, int HeightTenthMm);

/// <summary>The profile of a section that follows the terrain (roads rule 3).</summary>
public static class TerrainFollowingProfile
{
    public static IReadOnlyList<ProfileSample> Sample(
        ITerrainReader terrain, ReadOnlySpan<Mm2> axis, int spacingMm, int smoothingMm) =>
        throw new NotImplementedException();
}
