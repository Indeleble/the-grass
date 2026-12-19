using System;

namespace TheGrass.Presentation.View;

// The search for the best dirty chunks of one region (story 037-1): rings of chunks around the one nearest to the pivot,
// stopping when no chunk of the rings left can beat the worst one kept. The order is the same as ranking them all.
public sealed partial class UploadScheduler
{
    // Slack on the reach of a ring so that float rounding never drops a chunk that ties with the worst one kept.
    private const double ReachSlack = 1e-4;

    // Keeps the best `room` dirty chunks of the region, in order, in _batch from `start`.
    private int SelectBestDirtyChunks(int region, int room, int start, WorldPoint pivot)
    {
        var area = AreaOf(region);
        var inSight = area.Intersect(_visible);
        var search = new RingSearch(room, start, _dirtyInRegion[region], pivot, _layout.ChunkSideMetres);
        SearchRings(ref search, inSight, Area.None, inView: true);
        if (!search.IsFull && search.Kept < search.Dirty)
        {
            // Everything dirty in sight is already kept: only what is out of sight is left to look for.
            SearchRings(ref search, area, inSight, inView: false);
        }

        return search.Kept;
    }

    private void SearchRings(ref RingSearch search, Area area, Area skip, bool inView)
    {
        if (area.IsEmpty)
        {
            return;
        }

        var (column, row) = search.StartIn(area);
        var rings = Math.Max(
            Math.Max(column - area.FirstColumn, area.LastColumn - column),
            Math.Max(row - area.FirstRow, area.LastRow - row));
        for (var ring = 0; ring <= rings && search.Kept < search.Dirty; ring++)
        {
            // A ring with nothing within reach of a full batch is followed only by rings that are farther away.
            if (ScanRing(ref search, area, skip, inView, (column, row, ring)) == 0 && ring > 0 && search.IsFull)
            {
                return;
            }
        }
    }

    // The cells of the ring that can still beat the worst one kept; returns how many it looked at.
    private int ScanRing(ref RingSearch search, Area area, Area skip, bool inView, (int Column, int Row, int Ring) at)
    {
        var (column, row, ring) = at;
        if (ring == 0)
        {
            return ScanRow(ref search, skip, inView, row, column, column);
        }

        var scanned = 0;
        var (firstColumn, lastColumn) = (Math.Max(area.FirstColumn, column - ring), Math.Min(area.LastColumn, column + ring));
        var (firstRow, lastRow) = (Math.Max(area.FirstRow, row - ring + 1), Math.Min(area.LastRow, row + ring - 1));
        if (row - ring >= area.FirstRow)
        {
            scanned += ScanRow(ref search, skip, inView, row - ring, firstColumn, lastColumn);
        }

        if (row + ring <= area.LastRow)
        {
            scanned += ScanRow(ref search, skip, inView, row + ring, firstColumn, lastColumn);
        }

        if (column - ring >= area.FirstColumn)
        {
            scanned += ScanColumn(ref search, skip, inView, column - ring, firstRow, lastRow);
        }

        if (column + ring <= area.LastColumn)
        {
            scanned += ScanColumn(ref search, skip, inView, column + ring, firstRow, lastRow);
        }

        return scanned;
    }

    private int ScanRow(ref RingSearch search, Area skip, bool inView, int row, int from, int to)
    {
        (from, to) = search.Reach(from, to, search.PivotColumn, row - search.PivotRow);
        for (var column = from; column <= to; column++)
        {
            Visit(ref search, skip, inView, column, row);
        }

        return Math.Max(0, to - from + 1);
    }

    private int ScanColumn(ref RingSearch search, Area skip, bool inView, int column, int from, int to)
    {
        (from, to) = search.Reach(from, to, search.PivotRow, column - search.PivotColumn);
        for (var row = from; row <= to; row++)
        {
            Visit(ref search, skip, inView, column, row);
        }

        return Math.Max(0, to - from + 1);
    }

    private void Visit(ref RingSearch search, Area skip, bool inView, int column, int row)
    {
        var chunk = (row * _layout.ChunksX) + column;
        if (skip.Contains(column, row) || !_dirty[chunk])
        {
            return;
        }

        search.Kept = KeepIfAmongBest(chunk, ChunkRank(chunk, inView, search.Pivot), search.Room, search.Start, search.Kept);
        if (search.IsFull)
        {
            search.SetWorst(_keptRanks[search.Room - 1].DistanceSquared);
        }
    }

    private Area AreaOf(int region)
    {
        var side = _layout.RegionSideChunks;
        var (firstColumn, firstRow) = (region % _regionsX * side, region / _regionsX * side);
        return new Area(
            firstColumn,
            Math.Min(firstColumn + side, _layout.ChunksX) - 1,
            firstRow,
            Math.Min(firstRow + side, _layout.ChunksZ) - 1);
    }

    private bool HasDirtyIn(Area area)
    {
        for (var row = area.FirstRow; row <= area.LastRow; row++)
        {
            for (var column = area.FirstColumn; column <= area.LastColumn; column++)
            {
                if (_dirty[(row * _layout.ChunksX) + column])
                {
                    return true;
                }
            }
        }

        return false;
    }

    // The chunks the box of the focus overlaps: a chunk is in view when its column and its row both overlap the box.
    private Area VisibleArea(in UploadFocus focus)
    {
        var (firstColumn, lastColumn) = OverlappedSpan(focus.VisibleMin.X, focus.VisibleMax.X, _layout.ChunksX);
        var (firstRow, lastRow) = OverlappedSpan(focus.VisibleMin.Z, focus.VisibleMax.Z, _layout.ChunksZ);
        return new Area(firstColumn, lastColumn, firstRow, lastRow);
    }

    private (int First, int Last) OverlappedSpan(float min, float max, int count)
    {
        var side = _layout.ChunkSideMetres;
        var (first, last) = (-1, -2);
        for (var index = 0; index < count; index++)
        {
            var low = index * side;
            if (low < max && low + side > min)
            {
                first = first < 0 ? index : first;
                last = index;
            }
        }

        return first < 0 ? (0, -1) : (first, last);
    }

    // A block of cells of the map, both ends included; empty when it ends before it starts.
    private readonly record struct Area(int FirstColumn, int LastColumn, int FirstRow, int LastRow)
    {
        public static Area None => new(0, -1, 0, -1);

        public bool IsEmpty => FirstColumn > LastColumn || FirstRow > LastRow;

        public bool Contains(int column, int row) =>
            column >= FirstColumn && column <= LastColumn && row >= FirstRow && row <= LastRow;

        public Area Intersect(Area other) => new(
            Math.Max(FirstColumn, other.FirstColumn),
            Math.Min(LastColumn, other.LastColumn),
            Math.Max(FirstRow, other.FirstRow),
            Math.Min(LastRow, other.LastRow));
    }

    // The state of one search: what it keeps, and where the pivot is in units of chunks (a chunk centre is a whole number).
    private struct RingSearch
    {
        private readonly double _sideSquared;
        private double _worstUnits;

        public RingSearch(int room, int start, int dirty, WorldPoint pivot, float chunkSideMetres)
        {
            (Room, Start, Dirty, Pivot) = (room, start, dirty, pivot);
            PivotColumn = (pivot.X / chunkSideMetres) - 0.5;
            PivotRow = (pivot.Z / chunkSideMetres) - 0.5;
            _sideSquared = (double)chunkSideMetres * chunkSideMetres;
            _worstUnits = double.PositiveInfinity;
        }

        public int Room { get; }

        public int Start { get; }

        // The dirty chunks of the region: once all are kept there is nothing left to look for.
        public int Dirty { get; }

        public WorldPoint Pivot { get; }

        public double PivotColumn { get; }

        public double PivotRow { get; }

        public int Kept { get; set; }

        public readonly bool IsFull => Kept == Room;

        public void SetWorst(float distanceSquaredMetres) => _worstUnits = distanceSquaredMetres / _sideSquared;

        // The cell of the area nearest to the pivot.
        public readonly (int Column, int Row) StartIn(Area area) => (
            (int)Math.Clamp(Math.Floor(PivotColumn + 0.5), area.FirstColumn, area.LastColumn),
            (int)Math.Clamp(Math.Floor(PivotRow + 0.5), area.FirstRow, area.LastRow));

        // The part of a straight run of cells that can still beat the worst one kept, given how far the run is from the pivot.
        public readonly (int From, int To) Reach(int from, int to, double pivotAlong, double distanceAcross)
        {
            if (!IsFull)
            {
                return (from, to);
            }

            var left = (_worstUnits * (1 + ReachSlack)) + ReachSlack - (distanceAcross * distanceAcross);
            if (left < 0)
            {
                return (from, from - 1);
            }

            var half = Math.Sqrt(left) + ReachSlack;
            return (
                (int)Math.Clamp(Math.Ceiling(pivotAlong - half), from, to + 1),
                (int)Math.Clamp(Math.Floor(pivotAlong + half), from - 1, to));
        }
    }
}
