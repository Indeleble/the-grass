using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Geometry;

// Gathers the cells of the map whose closed square the added segments touch, each once, in the order in which
// they are first reached (ADR-0016 D5). A segment is walked line by line along its major axis U, so the work is
// linear in its length; a line is a column when U is X and a row when U is Z.
internal sealed class Supercover(int cellsX, int cellsZ)
{
    private readonly List<GridCell> _cells = [];
    private readonly HashSet<GridCell> _taken = [];

    private readonly record struct Segment(long FromU, long FromV, long ToU, long ToV, bool AlongX);

    // To be called once, with at least one vertex.
    public GridCell[] Walk(ReadOnlySpan<Mm2> polyline)
    {
        // On a grid line or corner, the cell to the east and south: a lone point crosses nothing.
        if (polyline.IndexOfAnyExcept(polyline[0]) < 0)
        {
            Add(
                (int)FloorDivide(polyline[0].X, GridResolve.CellSizeMm),
                (int)FloorDivide(polyline[0].Z, GridResolve.CellSizeMm));
            return [.. _cells];
        }

        var backwards = RunsBackwards(polyline);
        for (var i = 1; i < polyline.Length; i++)
        {
            var (from, to) = backwards ? (polyline[^i], polyline[^(i + 1)]) : (polyline[i - 1], polyline[i]);
            if (from != to)
            {
                AddSegment(from, to);
            }
        }

        if (backwards)
        {
            _cells.Reverse();
        }

        return [.. _cells];
    }

    // Whether the reversed polyline comes first in (z, x) order, vertex by vertex.
    private static bool RunsBackwards(ReadOnlySpan<Mm2> polyline)
    {
        for (var i = 0; i < polyline.Length / 2; i++)
        {
            var (start, end) = (polyline[i], polyline[^(i + 1)]);
            if (start != end)
            {
                return (end.Z, end.X).CompareTo((start.Z, start.X)) < 0;
            }
        }

        return false;
    }

    private void AddSegment(Mm2 from, Mm2 to)
    {
        var segment = Math.Abs((long)to.X - from.X) >= Math.Abs((long)to.Z - from.Z)
            ? new Segment(from.X, from.Z, to.X, to.Z, true)
            : new Segment(from.Z, from.X, to.Z, to.X, false);
        var (first, last) = LinesTouched(
            Math.Min(segment.FromU, segment.ToU),
            Math.Max(segment.FromU, segment.ToU),
            GridResolve.CellSizeMm,
            segment.AlongX ? cellsX : cellsZ);
        for (var i = 0; i <= last - first; i++)
        {
            AddLine(segment, segment.ToU > segment.FromU ? first + i : last - i);
        }
    }

    // The cells of one line: those between the two values of V at the ends of the part of the segment inside it.
    private void AddLine(Segment segment, int line)
    {
        var west = (long)line * GridResolve.CellSizeMm;
        var low = Math.Max(west, Math.Min(segment.FromU, segment.ToU));
        var high = Math.Min(west + GridResolve.CellSizeMm, Math.Max(segment.FromU, segment.ToU));
        var length = Math.Abs(segment.ToU - segment.FromU);

        // V times the length of the segment along U, which keeps it a whole number.
        Int128 ScaledV(long u) =>
            ((Int128)segment.FromV * length)
            + ((Int128)(segment.ToV - segment.FromV) * Math.Abs(u - segment.FromU));

        var atLow = ScaledV(low);
        var atHigh = ScaledV(high);
        var (first, last) = LinesTouched(
            Int128.Min(atLow, atHigh),
            Int128.Max(atLow, atHigh),
            (Int128)length * GridResolve.CellSizeMm,
            segment.AlongX ? cellsZ : cellsX);
        for (var i = 0; i <= last - first; i++)
        {
            var across = segment.ToV >= segment.FromV ? first + i : last - i;
            Add(segment.AlongX ? line : across, segment.AlongX ? across : line);
        }
    }

    private void Add(int x, int z)
    {
        var cell = new GridCell(x, z);
        if (x >= 0 && x < cellsX && z >= 0 && z < cellsZ && _taken.Add(cell))
        {
            _cells.Add(cell);
        }
    }

    // The lines of the map whose closed strip meets the closed interval; none if First is after Last.
    private static (int First, int Last) LinesTouched(Int128 low, Int128 high, Int128 side, int count)
    {
        var first = -FloorDivide(-low, side) - 1;
        var last = FloorDivide(high, side);

        return ((int)Int128.Clamp(first, 0, count), (int)Int128.Clamp(last, -1, count - 1));
    }

    private static Int128 FloorDivide(Int128 numerator, Int128 denominator)
    {
        var (quotient, remainder) = Int128.DivRem(numerator, denominator);

        return remainder < 0 ? quotient - 1 : quotient;
    }
}
