using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>
/// Finds the new surfaces of the area that are steeper than their ground holds, in any direction: the grid is
/// read as the triangles of a corner cell and its neighbour along each axis.
/// </summary>
internal static class SlopeCheck
{
    // A level is a whole number of units, so a difference of two can be one over that of the drawn plane.
    private const int RoundingUnits = 1;

    private const double CellM = GridResolve.CellSizeMm / 1000.0;

    public static IReadOnlyList<CellIndex> TooSteep(
        GridShape shape, ColumnGround ground, IReadOnlyDictionary<CellIndex, PlannedCell> area)
    {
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
                    Check(ground, triangle, steep);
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

    private static void Check(ColumnGround ground, ReadOnlySpan<PlannedCell> triangle, HashSet<CellIndex> steep)
    {
        var limit = double.PositiveInfinity;
        var changed = 0;
        foreach (var cell in triangle)
        {
            if (cell.Target != cell.Current)
            {
                changed++;
                limit = Math.Min(limit, Limit(ground, cell));
            }
        }

        var after = Gradient(triangle[0].Target, triangle[1].Target, triangle[2].Target);
        // A triangle only partly changed that gets no steeper is the natural slope the order leaves alone.
        var isNew = changed == triangle.Length
            || (changed > 0 && after > Gradient(triangle[0].Current, triangle[1].Current, triangle[2].Current));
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
        var angle = cell.Target.Units > cell.Current.Units
            ? ground.FillAngleDeg
            : ground.ExposedAngleDeg(cell.Cell, cell.Target.Units);

        return ColumnGround.IsVertical(angle)
            ? double.PositiveInfinity
            : ColumnGround.Tangent(angle) * CellM * Elevation.UnitsPerMetre;
    }

    private static double Gradient(Elevation corner, Elevation alongX, Elevation alongZ)
    {
        double x = Math.Max(0, Math.Abs((long)alongX.Units - corner.Units) - RoundingUnits);
        double z = Math.Max(0, Math.Abs((long)alongZ.Units - corner.Units) - RoundingUnits);

        return Math.Sqrt((x * x) + (z * z));
    }
}
