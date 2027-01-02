using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Geometry;

/// <summary>The only way from shapes to cells of the terrain grid (ADR-0016 D5).</summary>
public static class GridResolve
{
    // The side of a cell is a technical constant, not balance: changing it invalidates the water calibration
    // (ADR-0001 D1, ADR-0008 D1).
    public const int CellSizeMm = 2000;

    private const int CentreOffsetMm = CellSizeMm / 2;

    /// <summary>
    /// The cells of the map whose centre is inside the polygon (E1), as runs sorted by row and column that
    /// neither overlap nor touch. A centre on a west or north edge is in and one on an east or south edge is
    /// out, so shapes that share edges never share a cell nor leave one out.
    /// </summary>
    /// <remarks>Even-odd rule, as <see cref="Predicates.Locate"/>: neither the first vertex nor the way round
    /// matters, also for a polygon that crosses itself. Linear in rows of the map times edges.</remarks>
    /// <param name="cellsX">Columns of the map; what falls outside it is cut off.</param>
    /// <param name="cellsZ">Rows of the map.</param>
    /// <exception cref="ArgumentException">Fewer than three vertices.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A negative size of the map.</exception>
    public static CellRowRun[] ShapeCells(ReadOnlySpan<Mm2> polygon, int cellsX, int cellsZ)
    {
        if (polygon.Length < 3)
        {
            throw new ArgumentException("A polygon has at least three vertices.", nameof(polygon));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(cellsX);
        ArgumentOutOfRangeException.ThrowIfNegative(cellsZ);

        var runs = new List<CellRowRun>();
        var crossings = new List<int>(polygon.Length);
        var (firstRow, endRow) = RowsReached(polygon, cellsZ);
        for (var row = firstRow; row < endRow; row++)
        {
            FindCrossings(polygon, row, cellsX, crossings);
            AddRuns(row, crossings, runs);
        }

        return [.. runs];
    }

    /// <summary>
    /// The cells of the map that the polyline crosses (supercover): those whose closed square it touches, in
    /// order of advance and each once. A polyline that never leaves its first point gives the cell of it.
    /// </summary>
    /// <remarks>The reversed polyline gives the reversed list, also where it comes back over a cell: the walk
    /// always goes the same way round and the result is turned afterwards. The only exception is a polyline equal
    /// to its own reverse, which cannot differ from it. Linear in the length inside the map.</remarks>
    /// <param name="cellsX">Columns of the map; what falls outside it is cut off.</param>
    /// <param name="cellsZ">Rows of the map.</param>
    /// <exception cref="ArgumentException">No vertices.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A negative size of the map.</exception>
    public static GridCell[] PolylineCells(ReadOnlySpan<Mm2> polyline, int cellsX, int cellsZ)
    {
        if (polyline.IsEmpty)
        {
            throw new ArgumentException("A polyline has at least one vertex.", nameof(polyline));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(cellsX);
        ArgumentOutOfRangeException.ThrowIfNegative(cellsZ);

        return new Supercover(cellsX, cellsZ).Walk(polyline);
    }

    /// <summary>The share of a length of piece <paramref name="index"/> of <paramref name="count"/>, in whole
    /// millimetres: the shares add up to the length (ADR-0020 D2).</summary>
    // The product does not fit in 32 bits.
    internal static long ShareOfLength(int lengthMm, int index, int count) =>
        ((long)lengthMm * (index + 1) / count) - ((long)lengthMm * index / count);

    // Straight parts give their two ends; arcs give the vertices of their halving. The view follows the same line.
    internal static List<Mm2> PolylineOf(Stroke stroke)
    {
        var points = stroke.Points;
        var polyline = new List<Mm2> { points[0].Position };
        for (var i = 0; i < stroke.Primitives.Length; i++)
        {
            var (start, end) = (points[i].Position, points[i + 1].Position);
            var sagitta = stroke.Primitives[i].SagittaMm;
            var vertices = new Mm2[ArcSampling.ChordCount(start, end, sagitta) + 1];
            ArcSampling.WriteVertices(start, end, sagitta, vertices);
            polyline.AddRange(vertices.AsSpan(1));
        }

        return polyline;
    }

    // The rows whose centres are between the north end of the polygon, included, and its south end, excluded.
    private static (int First, int End) RowsReached(ReadOnlySpan<Mm2> polygon, int cellsZ)
    {
        var north = polygon[0].Z;
        var south = polygon[0].Z;
        foreach (var vertex in polygon)
        {
            north = Math.Min(north, vertex.Z);
            south = Math.Max(south, vertex.Z);
        }

        return (FirstCellFrom(north, 1, cellsZ), FirstCellFrom(south, 1, cellsZ));
    }

    // Where the line of centres of the row enters and leaves the polygon, as columns in ascending order.
    private static void FindCrossings(ReadOnlySpan<Mm2> polygon, int row, int cellsX, List<int> crossings)
    {
        var z = ((long)row * CellSizeMm) + CentreOffsetMm;
        crossings.Clear();
        var from = polygon[^1];
        foreach (var to in polygon)
        {
            // An edge owns its north end only: a row through a vertex counts it once, a horizontal edge never.
            if ((from.Z > z) != (to.Z > z))
            {
                crossings.Add(FirstColumnFromEdge(from, to, z, cellsX));
            }

            from = to;
        }

        crossings.Sort();
    }

    // The edge is at x = numerator / height on that Z. Three factors, hence Int128 (ADR-0016 D2).
    private static int FirstColumnFromEdge(Mm2 from, Mm2 to, long z, int cellsX)
    {
        var (north, south) = from.Z < to.Z ? (from, to) : (to, from);
        var height = (long)south.Z - north.Z;
        var numerator = ((Int128)north.X * height) + ((Int128)(z - north.Z) * ((long)south.X - north.X));

        return FirstCellFrom(numerator, height, cellsX);
    }

    // The first cell of a line whose centre is at or after numerator / denominator millimetres, kept within
    // 0 to count. It gives both the start of an interval and the cell after its end: the half-open rule.
    private static int FirstCellFrom(Int128 numerator, long denominator, int count)
    {
        var (quotient, remainder) = Int128.DivRem(
            numerator - ((Int128)denominator * CentreOffsetMm),
            (Int128)denominator * CellSizeMm);

        // The division truncates towards zero, which already rounds a negative quotient up.
        if (remainder > 0)
        {
            quotient++;
        }

        return (int)Int128.Clamp(quotient, 0, count);
    }

    private static void AddRuns(int row, List<int> crossings, List<CellRowRun> runs)
    {
        for (var i = 0; i < crossings.Count; i += 2)
        {
            var first = crossings[i];
            var last = crossings[i + 1] - 1;
            if (last < first)
            {
                continue;
            }

            // The gap between two parts of the shape may hold no centre.
            if (runs.Count > 0 && runs[^1].Row == row && runs[^1].LastX + 1 == first)
            {
                runs[^1] = runs[^1] with { LastX = last };
            }
            else
            {
                runs.Add(new(row, first, last));
            }
        }
    }
}
