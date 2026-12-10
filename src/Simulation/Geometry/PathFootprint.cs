using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Geometry;

/// <summary>The cells of a road (ADR-0016 D4).</summary>
public static class PathFootprint
{
    /// <summary>
    /// The union of the cells whose centre is inside one of the polygons and the cells that one of the axes
    /// crosses, so that a road narrower than a cell has no gaps. Runs sorted by row and column that neither
    /// overlap nor touch, whatever the order of the polygons and axes.
    /// </summary>
    /// <param name="cellsX">Columns of the map; what falls outside it is cut off.</param>
    /// <param name="cellsZ">Rows of the map.</param>
    /// <exception cref="ArgumentException">A polygon with fewer than three vertices or an empty axis.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A negative size of the map.</exception>
    public static CellRowRun[] Cells(
        ReadOnlySpan<Mm2[]> polygons, ReadOnlySpan<Mm2[]> axes, int cellsX, int cellsZ)
    {
        var runs = new List<CellRowRun>();
        foreach (var polygon in polygons)
        {
            runs.AddRange(GridResolve.ShapeCells(polygon, cellsX, cellsZ));
        }

        foreach (var axis in axes)
        {
            foreach (var cell in GridResolve.PolylineCells(axis, cellsX, cellsZ))
            {
                runs.Add(new(cell.Z, cell.X, cell.X));
            }
        }

        return Merge(runs);
    }

    private static CellRowRun[] Merge(List<CellRowRun> runs)
    {
        runs.Sort(static (a, b) => (a.Row, a.FirstX).CompareTo((b.Row, b.FirstX)));
        var merged = new List<CellRowRun>(runs.Count);
        foreach (var run in runs)
        {
            if (merged.Count > 0 && merged[^1].Row == run.Row && run.FirstX <= merged[^1].LastX + 1)
            {
                merged[^1] = merged[^1] with { LastX = Math.Max(merged[^1].LastX, run.LastX) };
            }
            else
            {
                merged.Add(run);
            }
        }

        return [.. merged];
    }
}
