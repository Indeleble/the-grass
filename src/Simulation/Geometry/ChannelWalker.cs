using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Geometry;

/// <summary>
/// Walks a polyline over the cells of the grid and keeps the faces it crosses, in order (ADR-0020 D2).
/// A point on a grid line belongs to the cell of higher index (half-open cells); a segment that only touches
/// a line crosses nothing. Where a path goes from one cell to a diagonal one through a corner, it goes by the
/// cell whose centre is nearest to the segment and, on a tie, by the one of lower index.
/// </summary>
internal sealed class ChannelWalker(int cellsX)
{
    private readonly List<FaceIndex> _faces = [];
    private readonly HashSet<FaceIndex> _inChain = [];
    private Cell? _cell;

    /// <summary>The first face the stroke passes through a second time.</summary>
    public FaceIndex? Repeated { get; private set; }

    public IReadOnlyList<FaceIndex> Faces => _faces;

    public void AddSegment(Mm2 from, Mm2 to)
    {
        if (from == to || Repeated is not null)
        {
            return;
        }

        var segment = new Segment(from, to);
        var (x, z) = (new Axis(from.X, to.X), new Axis(from.Z, to.Z));
        var leading = new Cell(x.Leading, z.Leading);
        if (_cell is { } previous)
        {
            Go(previous, leading, segment);
        }

        WalkInterior(leading, x, z, segment);
        _cell = new Cell(x.Trailing, z.Trailing);
    }

    private void WalkInterior(Cell start, Axis x, Axis z, Segment segment)
    {
        var cell = start;
        int i = 0, j = 0;
        while (i < x.Count || j < z.Count)
        {
            var order = Order(x, i, z, j);
            var next = cell with
            {
                X = cell.X + (order <= 0 ? x.Step : 0),
                Z = cell.Z + (order >= 0 ? z.Step : 0),
            };
            Go(cell, next, segment);
            cell = next;
            i += order <= 0 ? 1 : 0;
            j += order >= 0 ? 1 : 0;
        }
    }

    // Which line comes first along the segment: negative x, positive z, zero both at a corner. Fractions
    // distance / length are compared by cross-multiplying.
    private static int Order(Axis x, int i, Axis z, int j)
    {
        if (i >= x.Count)
        {
            return 1;
        }

        if (j >= z.Count)
        {
            return -1;
        }

        return ((long)x.DistanceToLine(i) * z.Length).CompareTo((long)z.DistanceToLine(j) * x.Length);
    }

    // Moves between two cells that touch, by a face or by a corner.
    private void Go(Cell from, Cell to, Segment segment)
    {
        if (from == to)
        {
            return;
        }

        if (from.X != to.X && from.Z != to.Z)
        {
            var through = NearerCentre(new Cell(to.X, from.Z), new Cell(from.X, to.Z), segment);
            Cross(from, through);
            Cross(through, to);
        }
        else
        {
            Cross(from, to);
        }
    }

    private Cell NearerCentre(Cell a, Cell b, Segment segment)
    {
        var byDistance = segment.CentreDistance(a).CompareTo(segment.CentreDistance(b));
        if (byDistance != 0)
        {
            return byDistance < 0 ? a : b;
        }

        return a.IndexIn(cellsX) < b.IndexIn(cellsX) ? a : b;
    }

    // The faces of the grid are stored as pairs: the east one of a cell and then its south one.
    private void Cross(Cell from, Cell to)
    {
        var low = new Cell(Math.Min(from.X, to.X), Math.Min(from.Z, to.Z));
        var south = from.Z != to.Z;
        Push(new FaceIndex((2 * low.IndexIn(cellsX)) + (south ? 1 : 0)));
    }

    // Going back through the face just crossed removes the excursion and both crossings.
    private void Push(FaceIndex face)
    {
        if (Repeated is not null)
        {
            return;
        }

        if (_faces.Count > 0 && _faces[^1] == face)
        {
            _faces.RemoveAt(_faces.Count - 1);
            _inChain.Remove(face);
        }
        else if (_inChain.Add(face))
        {
            _faces.Add(face);
        }
        else
        {
            Repeated = face;
        }
    }

    private readonly record struct Cell(int X, int Z)
    {
        public int IndexIn(int cellsX) => (Z * cellsX) + X;
    }

    private readonly record struct Segment(Mm2 From, Mm2 To)
    {
        // Twice the area of the triangle from the segment to the centre: proportional to the distance.
        public long CentreDistance(Cell cell)
        {
            var half = GridResolve.CellSizeMm / 2;
            long centreX = ((long)cell.X * GridResolve.CellSizeMm) + half;
            long centreZ = ((long)cell.Z * GridResolve.CellSizeMm) + half;
            var cross = ((centreX - From.X) * ((long)To.Z - From.Z)) - ((centreZ - From.Z) * ((long)To.X - From.X));

            return Math.Abs(cross);
        }
    }

    // One coordinate of a segment: the cells it starts and ends in, and the grid lines strictly between.
    private readonly record struct Axis(int From, int To)
    {
        private const int Side = GridResolve.CellSizeMm;

        public int Step => Math.Sign(To - From);

        public int Length => Math.Abs(To - From);

        // Of the cell that a point on a line leaves behind, going the way of the segment.
        public int Leading => Step < 0 ? ((From + Side - 1) / Side) - 1 : From / Side;

        public int Trailing => Step > 0 ? ((To + Side - 1) / Side) - 1 : To / Side;

        public int Count => Math.Abs(Trailing - Leading);

        public int DistanceToLine(int index) => Math.Abs(((Leading + (Step * (index + 1)) + (Step < 0 ? 1 : 0)) * Side) - From);
    }
}
