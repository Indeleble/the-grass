using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>From the polyline drawn for a free wall to its lines, one per straight stretch (terraforming, rules 9 and
/// 9a).</summary>
internal static class FreeWallLines
{
    /// <summary>The lines of a polyline inside the map. A cell that several stretches cross, such as that of a bend, is
    /// of the first one, and the others have a line for each part they keep, no longer than it; a stretch without a
    /// millimetre for each of its cells is left out.</summary>
    /// <param name="taken">The cells the strokes before this one hold; those of this one are added.</param>
    public static ImmutableArray<WallLine> Of(
        ImmutableArray<Mm2> points, GridShape shape, byte material, Elevation crown, HashSet<CellIndex> taken)
    {
        var lines = ImmutableArray.CreateBuilder<WallLine>();
        for (var i = 1; i < (points.IsDefault ? 0 : points.Length); i++)
        {
            var stretch = new WallStretch(points[i - 1], points[i]);
            foreach (var part in OwnParts(stretch, shape, taken))
            {
                taken.UnionWith(part.Cells);
                var line = new WallStretch(PointAt(stretch, part.Reach.From), PointAt(stretch, part.Reach.To));

                // The length is never under the longer axis, so it has a millimetre for each cell too.
                var lengthMm = checked((int)BranchAxis.LengthBetween(line.From, line.To));
                lines.Add(new WallLine([.. part.Cells], FacingOf(stretch), material, FlatCrown: crown, LengthMm: lengthMm)
                {
                    Line = line,
                });
            }
        }

        return lines.ToImmutable();
    }

    // How far along the longer axis of a stretch something goes, in millimetres from its start.
    private readonly record struct Reach(long From, long To);

    private sealed record Part(List<CellIndex> Cells, Reach Reach);

    // The runs of cells of the stretch that no other wall holds, in its order.
    private static List<Part> OwnParts(WallStretch stretch, GridShape shape, HashSet<CellIndex> taken)
    {
        var parts = new List<Part>();
        var whole = new Reach(0, LongerAxisMm(stretch));
        var (bendAtStart, bendAtEnd) = (whole.From, whole.To);
        foreach (var at in GridResolve.PolylineCells([stretch.From, stretch.To], shape.WidthCells, shape.HeightCells))
        {
            var cell = shape.IndexOf(at);
            var reach = Within(stretch, at, whole);
            if (taken.Contains(cell))
            {
                bendAtStart = reach.From == whole.From ? Math.Max(bendAtStart, reach.To) : bendAtStart;
                bendAtEnd = reach.To == whole.To ? Math.Min(bendAtEnd, reach.From) : bendAtEnd;
            }
            else if (parts.Count > 0 && reach.From <= parts[^1].Reach.To)
            {
                parts[^1].Cells.Add(cell);
                parts[^1] = parts[^1] with { Reach = new(parts[^1].Reach.From, Math.Max(parts[^1].Reach.To, reach.To)) };
            }
            else
            {
                parts.Add(new Part([cell], reach));
            }
        }

        var hasAPieceForEach = whole.To >= parts.Sum(part => part.Cells.Count);
        return hasAPieceForEach ? [.. parts.Select(Measured)] : [];

        // A wall that starts or ends in a cell of another, as at a bend, is measured from that end.
        Part Measured(Part part) => part with
        {
            Reach = WithAMillimetreForEach(part.Cells.Count, whole, new(
                part.Reach.From <= bendAtStart ? whole.From : part.Reach.From,
                part.Reach.To >= bendAtEnd ? whole.To : part.Reach.To)),
        };
    }

    // The part of the stretch in the closed square of a cell it touches, rounded outwards.
    private static Reach Within(WallStretch stretch, GridCell cell, Reach whole)
    {
        var alongX = Between(stretch.From.X, stretch.To.X, cell.X, whole);
        var alongZ = Between(stretch.From.Z, stretch.To.Z, cell.Z, whole);
        return new(Math.Max(alongX.From, alongZ.From), Math.Min(alongX.To, alongZ.To));
    }

    private static Reach Between(int from, int to, int line, Reach whole)
    {
        var advance = (long)to - from;
        if (advance == 0)
        {
            return whole;
        }

        var low = ((long)line * GridResolve.CellSizeMm) - from;
        var high = low + GridResolve.CellSizeMm;
        var (enters, leaves) = advance > 0 ? (low, high) : (-high, -low);
        var speed = Math.Abs(advance);
        return new(
            Math.Max(whole.From, enters * whole.To / speed),
            Math.Min(whole.To, ((leaves * whole.To) + speed - 1) / speed));
    }

    // A line that only grazes the corner of a cell has nothing in it, and the cell has to be walled all the same.
    private static Reach WithAMillimetreForEach(int cells, Reach whole, Reach reach)
    {
        var to = Math.Min(whole.To, Math.Max(reach.To, reach.From + cells));
        return new(Math.Min(reach.From, to - cells), to);
    }

    private static long LongerAxisMm(WallStretch stretch) =>
        Math.Max(Math.Abs((long)stretch.To.X - stretch.From.X), Math.Abs((long)stretch.To.Z - stretch.From.Z));

    private static Mm2 PointAt(WallStretch stretch, long alongMm)
    {
        var length = LongerAxisMm(stretch);
        return new(
            (int)(stretch.From.X + (((long)stretch.To.X - stretch.From.X) * alongMm / length)),
            (int)(stretch.From.Z + (((long)stretch.To.Z - stretch.From.Z) * alongMm / length)));
    }

    // The perpendicular of the stretch, to the nearest of the eight directions: a diagonal from 22.5 degrees off an
    // axis, where the shorter side over the longer one passes the square root of 2 less 1.
    private static StepDirection FacingOf(WallStretch stretch)
    {
        var (x, z) = ((long)stretch.From.Z - stretch.To.Z, (long)stretch.To.X - stretch.From.X);
        var longer = Math.Max(Math.Abs(x), Math.Abs(z));
        var both = (Int128)Math.Abs(x) + Math.Abs(z);
        var isDiagonal = both * both > 2 * (Int128)longer * longer;
        var step = (
            isDiagonal || Math.Abs(x) == longer ? Math.Sign(x) : 0,
            isDiagonal || Math.Abs(z) == longer ? Math.Sign(z) : 0);

        foreach (var direction in StepGeometry.Directions)
        {
            if (StepGeometry.Offset(direction) == step)
            {
                return direction;
            }
        }

        throw new ArgumentException("A stretch without length faces nowhere.", nameof(stretch));
    }
}
