using System;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;
using static TheGrass.Simulation.Roads.GroundSurface;

namespace TheGrass.Simulation.Roads;

/// <summary>A pillar of a footbridge (roads rule 9), centred on the width of its deck.</summary>
/// <param name="DistanceTenthMm">How far along the axis it stands, seen from above.</param>
/// <param name="Point">Where it stands, to the nearest millimetre.</param>
/// <param name="Cell">The cell it takes: the one of lower index when it stands on a border.</param>
public readonly record struct FootbridgePier(long DistanceTenthMm, Mm2 Point, CellIndex Cell);

/// <summary>Where the pillars of a deck stand (roads rule 9). Pure.</summary>
internal static class FootbridgePiers
{
    // Pillars are placed in tenths of a millimetre so that equal spans stay equal.
    /// <summary>One at each end and as few between them as no span longer than the spacing asks, all at equal
    /// distances along the axis.</summary>
    public static ImmutableArray<FootbridgePier> Along(ReadOnlySpan<Mm2> axis, int spacingMm, GridShape shape)
    {
        if (axis.Length < 2)
        {
            return [];
        }

        var lengths = TerrainFollowingProfile.LengthsOf(axis);
        var spans = (int)Math.Max(1, (lengths[^1] + spacingMm - 1) / spacingMm);
        var piers = ImmutableArray.CreateBuilder<FootbridgePier>(spans + 1);
        foreach (var i in Enumerable.Range(0, spans + 1))
        {
            var distance = (long)Exact.Rounded((Int128)lengths[^1] * TenthMmPerMm * i, spans);
            piers.Add(At(axis, lengths, distance, shape));
        }

        return piers.MoveToImmutable();
    }

    private static FootbridgePier At(ReadOnlySpan<Mm2> axis, long[] lengths, long distance, GridShape shape)
    {
        var next = 1;
        while (next + 1 < axis.Length && lengths[next] * TenthMmPerMm < distance)
        {
            next++;
        }

        var (from, to) = (axis[next - 1], axis[next]);
        var past = distance - (lengths[next - 1] * TenthMmPerMm);
        var run = Math.Max(1, (lengths[next] - lengths[next - 1]) * TenthMmPerMm);
        long Between(int low, int high) =>
            ((long)low * TenthMmPerMm) + (long)Exact.Rounded((Int128)((long)high - low) * TenthMmPerMm * past, run);
        var (x, z) = (Between(from.X, to.X), Between(from.Z, to.Z));
        var point = new Mm2((int)Exact.Rounded(x, TenthMmPerMm), (int)Exact.Rounded(z, TenthMmPerMm));
        var cell = new GridCell(CellOf(x, shape.WidthCells), CellOf(z, shape.HeightCells));

        return new(distance, point, shape.IndexOf(cell));
    }

    // A border belongs to the cell before it.
    private static int CellOf(long tenthMm, int cells) =>
        (int)Math.Clamp((tenthMm - 1) / ((long)GridResolve.CellSizeMm * TenthMmPerMm), 0, cells - 1);
}
