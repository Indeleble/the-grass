using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>From the polyline drawn for a free wall to its lines, one per straight stretch (terraforming, rules 9 and
/// 9a).</summary>
internal static class FreeWallLines
{
    /// <param name="taken">The cells the strokes before this one hold; those of this one are added.</param>
    public static ImmutableArray<WallLine> Of(
        ImmutableArray<Mm2> points, GridShape shape, byte material, Elevation crown, HashSet<CellIndex> taken) => [];
}
