using System;
using System.Collections.Generic;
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

/// <summary>A stretch of a deck over the cells of roads, between the two pillars that flank it.</summary>
internal readonly record struct SpanOverRoads(long FromTenthMm, long ToTenthMm);

/// <summary>Where the pillars of a deck stand (roads rule 9). Pure.</summary>
internal static class FootbridgePiers
{
    // Pillars are placed in tenths of a millimetre so that equal spans stay equal.
    /// <summary>One at each end and one at each side of every span over roads; between two of those, as few as
    /// no span longer than the spacing asks, at equal distances along the axis. A span over roads takes none.
    /// </summary>
    public static ImmutableArray<FootbridgePier> Along(
        ReadOnlySpan<Mm2> axis, int spacingMm, GridShape shape, IReadOnlyList<SpanOverRoads> overRoads)
    {
        if (axis.Length < 2)
        {
            return [];
        }

        var lengths = TerrainFollowingProfile.LengthsOf(axis);
        var fixedAt = overRoads.SelectMany(span => new[] { span.FromTenthMm, span.ToTenthMm })
            .Append(0)
            .Append(lengths[^1] * TenthMmPerMm)
            .Distinct()
            .Order()
            .ToArray();
        var piers = ImmutableArray.CreateBuilder<FootbridgePier>();
        piers.Add(At(axis, lengths, 0, shape));
        foreach (var (from, to) in fixedAt.Zip(fixedAt.Skip(1)))
        {
            var spacing = (long)spacingMm * TenthMmPerMm;
            var spans = overRoads.Contains(new(from, to)) ? 1 : (int)((to - from + spacing - 1) / spacing);
            foreach (var i in Enumerable.Range(1, spans))
            {
                piers.Add(At(axis, lengths, from + (long)Exact.Rounded((Int128)(to - from) * i, spans), shape));
            }
        }

        return piers.ToImmutable();
    }

    /// <summary>The spans of the axis over cells of roads, in order along it. Each one goes from the nearest
    /// point before those cells whose pillar would stand off them to the nearest one after them.</summary>
    public static List<SpanOverRoads> SpansOver(ReadOnlySpan<Mm2> axis, GridShape shape, Func<CellIndex, bool> isRoad)
    {
        var spans = new List<SpanOverRoads>();
        if (axis.Length < 2)
        {
            return spans;
        }

        var points = axis.ToArray();
        var lengths = TerrainFollowingProfile.LengthsOf(axis);
        bool IsOnRoad(long distance) => isRoad(At(points, lengths, distance, shape).Cell);
        var borders = BordersAlong(points, lengths);
        foreach (var (from, to) in borders.Zip(borders.Skip(1)).Where(pair => IsOnRoad((pair.First + pair.Second) / 2)))
        {
            var span = new SpanOverRoads(Before(from, IsOnRoad), After(to, lengths[^1] * TenthMmPerMm, IsOnRoad));
            if (spans.Count > 0 && spans[^1].ToTenthMm > span.FromTenthMm)
            {
                spans[^1] = spans[^1] with { ToTenthMm = span.ToTenthMm };
            }
            else
            {
                spans.Add(span);
            }
        }

        return spans;
    }

    private static long Before(long distance, Func<long, bool> isOnRoad)
    {
        while (distance > 0 && isOnRoad(distance))
        {
            distance--;
        }

        return distance;
    }

    private static long After(long distance, long end, Func<long, bool> isOnRoad)
    {
        while (distance < end && isOnRoad(distance))
        {
            distance++;
        }

        return distance;
    }

    // Where the axis crosses a border between cells, with its ends and vertices: between two of them it stays
    // in one cell.
    private static long[] BordersAlong(Mm2[] axis, long[] lengths)
    {
        var borders = new SortedSet<long>();
        for (var i = 1; i < axis.Length; i++)
        {
            var (from, to) = (axis[i - 1], axis[i]);
            var (start, end) = (lengths[i - 1] * TenthMmPerMm, lengths[i] * TenthMmPerMm);
            borders.Add(start);
            borders.Add(end);
            AddBordersOf(borders, from.X, to.X, start, end);
            AddBordersOf(borders, from.Z, to.Z, start, end);
        }

        return [.. borders];
    }

    private static void AddBordersOf(SortedSet<long> borders, int from, int to, long start, long end)
    {
        if (from == to)
        {
            return;
        }

        const int Cell = GridResolve.CellSizeMm;
        var (low, high) = (Math.Min(from, to), Math.Max(from, to));
        for (var line = ((low / Cell) + 1) * Cell; line < high; line += Cell)
        {
            var part = Exact.Rounded((Int128)(end - start) * Math.Abs(line - from), high - low);
            borders.Add(start + (long)part);
        }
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
