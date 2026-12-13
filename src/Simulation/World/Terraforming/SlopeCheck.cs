using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>
/// Finds the new surfaces of the area that are steeper than their ground holds, in any direction: the grid is
/// read as the triangles of a corner cell and its neighbour along each axis. A step a wall holds is measured
/// from its crown (terraforming, rule 9).
/// </summary>
internal static class SlopeCheck
{
    // A level is a whole number of units, so a difference of two can be one over that of the drawn plane.
    private const int RoundingUnits = 1;

    private const double CellM = GridResolve.CellSizeMm / 1000.0;

    public static IReadOnlyList<CellIndex> TooSteep(
        GridShape shape,
        ColumnGround ground,
        IReadOnlyDictionary<CellIndex, PlannedCell> area,
        StandingWalls walls)
    {
        var site = new Site(shape, ground, walls);
        var steep = new HashSet<CellIndex>();
        Span<PlannedCell> triangle = stackalloc PlannedCell[3];
        foreach (var corner in area.Values)
        {
            var at = shape.CellAt(corner.Cell);
            for (var i = 0; i < 4; i++)
            {
                var besideX = new GridCell(at.X + ((i & 1) == 0 ? 1 : -1), at.Z);
                var besideZ = new GridCell(at.X, at.Z + ((i & 2) == 0 ? 1 : -1));
                if (TryGet(shape, area, besideX, out var alongX) && TryGet(shape, area, besideZ, out var alongZ))
                {
                    triangle[0] = corner;
                    triangle[1] = alongX;
                    triangle[2] = alongZ;
                    Check(site, triangle, steep);
                }
            }
        }

        return [.. steep.OrderBy(cell => cell.Value)];
    }

    private static bool TryGet(
        GridShape shape, IReadOnlyDictionary<CellIndex, PlannedCell> area, GridCell at, out PlannedCell cell)
    {
        cell = default;

        return at.X >= 0 && at.X < shape.WidthCells && at.Z >= 0 && at.Z < shape.HeightCells
            && area.TryGetValue(shape.IndexOf(at), out cell);
    }

    private static void Check(Site site, ReadOnlySpan<PlannedCell> triangle, HashSet<CellIndex> steep)
    {
        var limit = double.PositiveInfinity;
        var changed = 0;
        foreach (var cell in triangle)
        {
            if (cell.Target != cell.Current)
            {
                changed++;
                limit = Math.Min(limit, Limit(site.Ground, cell));
            }
        }

        var after = Gradient(site, triangle, isAfter: true);
        // A triangle only partly changed that gets no steeper is the natural slope the order leaves alone. A wall
        // of the order does not stand yet, so what was there before is the gentler of with and without walls.
        var isNew = changed == triangle.Length
            || (changed > 0 && after > Math.Min(
                Gradient(site, triangle, isAfter: false),
                Gradient(
                    triangle[1].Current.Units - (double)triangle[0].Current.Units,
                    triangle[2].Current.Units - (double)triangle[0].Current.Units)));
        if (!isNew || after <= limit)
        {
            return;
        }

        foreach (var cell in triangle)
        {
            if (cell.Target != cell.Current)
            {
                steep.Add(cell.Cell);
            }
        }
    }

    // In units of elevation of rise per cell of run.
    private static double Limit(ColumnGround ground, PlannedCell cell)
    {
        var risePerM = cell.Target.Units > cell.Current.Units
            ? ground.FillRisePerM
            : ColumnGround.RisePerM(ground.ExposedAngleDeg(cell.Cell, cell.Target.Units));

        return risePerM * CellM;
    }

    // The levels as the walls show them: each end of a side as seen from the other one.
    private static double Gradient(Site site, ReadOnlySpan<PlannedCell> triangle, bool isAfter) => Gradient(
        Step(site, triangle[0], triangle[1], isAfter),
        Step(site, triangle[0], triangle[2], isAfter));

    private static double Step(Site site, PlannedCell from, PlannedCell to, bool isAfter)
    {
        var at = site.Shape.CellAt(from.Cell);
        var next = site.Shape.CellAt(to.Cell);
        var level = isAfter ? from.Target : from.Current;
        var other = isAfter ? to.Target : to.Current;

        return site.Walls.CutBankFrom(next, at, other.Units) - site.Walls.CutBankFrom(at, next, level.Units);
    }

    private static double Gradient(double stepX, double stepZ)
    {
        var x = Math.Max(0, Math.Abs(stepX) - RoundingUnits);
        var z = Math.Max(0, Math.Abs(stepZ) - RoundingUnits);

        return Math.Sqrt((x * x) + (z * z));
    }

    private readonly record struct Site(GridShape Shape, ColumnGround Ground, StandingWalls Walls);
}
