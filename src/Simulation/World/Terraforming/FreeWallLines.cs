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
    /// of the first one; a stretch without a millimetre for each of its cells is left out.</summary>
    /// <param name="taken">The cells the strokes before this one hold; those of this one are added.</param>
    public static ImmutableArray<WallLine> Of(
        ImmutableArray<Mm2> points, GridShape shape, byte material, Elevation crown, HashSet<CellIndex> taken)
    {
        var lines = ImmutableArray.CreateBuilder<WallLine>();
        for (var i = 1; i < (points.IsDefault ? 0 : points.Length); i++)
        {
            var stretch = new WallStretch(points[i - 1], points[i]);
            ImmutableArray<CellIndex> cells =
            [
                .. GridResolve.PolylineCells([stretch.From, stretch.To], shape.WidthCells, shape.HeightCells)
                    .Select(shape.IndexOf)
                    .Where(cell => !taken.Contains(cell)),
            ];

            // The length is never under the longer axis, so it has a millimetre for each cell too.
            if (cells.IsEmpty || !stretch.HasAPieceForEach(cells.Length))
            {
                continue;
            }

            taken.UnionWith(cells);
            var lengthMm = checked((int)BranchAxis.LengthBetween(stretch.From, stretch.To));
            lines.Add(new WallLine(cells, FacingOf(stretch), material, FlatCrown: crown, LengthMm: lengthMm)
            {
                Line = stretch,
            });
        }

        return lines.ToImmutable();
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
