using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

// CA-GEO008-1 to 4: the cells a polyline crosses (supercover) and the footprint of a road (ADR-0016 D4, D5).
// A cell is crossed when the polyline touches its closed square.
public class PolylineCellsTests
{
    private const int Seed = 8008;
    private const int Side = 40;
    private const int CellMm = GridResolve.CellSizeMm;

    [Fact]
    public void SegmentThroughACorner_TakesEveryCellItTouches_InOrderOfAdvance()
    {
        var cells = Resolve(new(1000, 1000), new(3000, 3000));

        Assert.Equal(4, cells.Length);
        Assert.Equal(new GridCell(0, 0), cells[0]);
        Assert.Equal(new GridCell(1, 1), cells[3]);
        Assert.Equal([new(0, 1), new(1, 0)], cells[1..3].OrderBy(cell => cell.X));
    }

    [Fact]
    public void SegmentAwayFromCorners_GivesTheCellsInOrder()
    {
        GridCell[] expected = [new(0, 0), new(1, 0), new(2, 0), new(2, 1)];

        Assert.Equal(expected, Resolve(new(500, 500), new(5500, 2500)));
        Assert.Equal(expected.Reverse(), Resolve(new(5500, 2500), new(500, 500)));
    }

    [Fact]
    public void SegmentAlongAGridLine_TakesTheCellsOnBothSides()
    {
        var cells = Resolve(new(1000, 2000), new(3000, 2000));

        Assert.Equal(
            [new(0, 0), new(0, 1), new(1, 0), new(1, 1)],
            cells.OrderBy(cell => cell.X).ThenBy(cell => cell.Z));
    }

    // A segment nearer to north-south is walked row by row, so that both sides advance together.
    [Fact]
    public void SegmentAlongAMeridianGridLine_AdvancesRowByRow()
    {
        GridCell[] expected = [new(0, 0), new(1, 0), new(0, 1), new(1, 1), new(0, 2), new(1, 2)];

        Assert.Equal(expected, Resolve(new(2000, 1000), new(2000, 5000)));
        Assert.Equal(expected.Reverse(), Resolve(new(2000, 5000), new(2000, 1000)));
    }

    [Fact]
    public void RandomSegments_TakeExactlyTheCellsTheyTouch()
    {
        var random = new Random(Seed);
        for (var i = 0; i < 2000; i++)
        {
            var from = RandomPoint(random, 12);
            var to = RandomPoint(random, 12);
            if (from == to)
            {
                continue;
            }

            var expected = Touched(from, to);

            Assert.Equal(expected, Resolve(from, to).OrderBy(cell => cell.Z).ThenBy(cell => cell.X));
        }
    }

    [Fact]
    public void VertexInTheMiddle_DoesNotRepeatCells()
    {
        GridCell[] expected = [new(0, 0), new(1, 0), new(2, 0), new(2, 1), new(2, 2)];

        Assert.Equal(expected, Resolve(new(1000, 1000), new(5000, 1000), new(5000, 5000)));
    }

    [Fact]
    public void ReversedPolyline_GivesTheSameCellsInReverseOrder_WithoutRepeats()
    {
        var random = new Random(Seed);
        for (var i = 0; i < 500; i++)
        {
            var polyline = Enumerable.Range(0, random.Next(2, 7)).Select(_ => RandomPoint(random, 12)).ToArray();

            var forwards = Resolve(polyline);
            var backwards = Resolve([.. polyline.Reverse()]);

            Assert.Equal(forwards.Reverse(), backwards);
            Assert.Equal(forwards.Length, forwards.Distinct().Count());
        }
    }

    [Theory]
    [InlineData(3000, 5000, 1, 2)]
    // On a corner: the cell to the east and south, as for any other point of the grid.
    [InlineData(2000, 2000, 1, 1)]
    public void PolylineOfOnePoint_GivesItsCell(int x, int z, int cellX, int cellZ)
    {
        Assert.Equal([new GridCell(cellX, cellZ)], Resolve(new Mm2(x, z)));
        Assert.Equal([new GridCell(cellX, cellZ)], Resolve(new(x, z), new(x, z)));
    }

    [Fact]
    public void EmptyPolyline_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => GridResolve.PolylineCells([], Side, Side));
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(10, -1)]
    public void NegativeMapSize_IsRejected(int cellsX, int cellsZ)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => GridResolve.PolylineCells([new Mm2(0, 0)], cellsX, cellsZ));
    }

    [Fact]
    public void CellsOutsideTheMap_AreCutOff()
    {
        Mm2[] across = [new(-5000, 1000), new(9000, 1000)];

        Assert.Equal([new(0, 0), new(1, 0), new(2, 0)], GridResolve.PolylineCells(across, 3, 1));
        Assert.Empty(GridResolve.PolylineCells([new Mm2(-1, 1000)], 3, 1));
        Assert.Empty(GridResolve.PolylineCells([new Mm2(int.MinValue, -3000), new(int.MaxValue, -3000)], 3, 1));
    }

    [Fact]
    public void Work_GrowsLinearlyWithTheLength()
    {
        var small = AllocatedBytes(ZigZag(500));
        var large = AllocatedBytes(ZigZag(4000));

        Assert.InRange(large, 1, small * 12);
    }

    [Fact]
    public void FootprintOfANarrowPath_AtAnyAngle_HasNoGaps()
    {
        var random = new Random(Seed);
        for (var i = 0; i < 500; i++)
        {
            Mm2 from = new(random.Next(20_000, 60_000), random.Next(20_000, 60_000));
            Mm2 to = new(random.Next(20_000, 60_000), random.Next(20_000, 60_000));
            if (from == to)
            {
                continue;
            }

            var cells = Expand(PathFootprint.Cells([Strip(from, to, 1500)], [[from, to]], Side, Side));

            Assert.Subset(cells.ToHashSet(), Resolve(from, to).ToHashSet());
            Assert.Equal(cells.Length, CountReachableByTheSides(cells));
        }
    }

    [Fact]
    public void Footprint_IsTheUnionOfTheCentresInsideAndTheCellsOfTheAxis()
    {
        // Centres of the cells 0 to 1 of the rows 0 and 1; the axis leaves the polygon eastwards on row 1.
        Mm2[] square = [new(0, 0), new(4000, 0), new(4000, 4000), new(0, 4000)];
        Mm2[] axis = [new(3000, 3000), new(9000, 3000)];

        var footprint = PathFootprint.Cells([square], [axis], Side, Side);

        CellRowRun[] expected = [new(0, 0, 1), new(1, 0, 4)];
        Assert.Equal(expected, footprint);
    }

    [Fact]
    public void Footprint_IsInCellIndexOrder_WhateverTheOrderOfTheParts()
    {
        Mm2[] north = [new(1000, 1000), new(7000, 1000)];
        Mm2[] south = [new(1000, 9000), new(7000, 9000)];

        var footprint = PathFootprint.Cells([], [south, north], Side, Side);

        CellRowRun[] expected = [new(0, 0, 3), new(4, 0, 3)];
        Assert.Equal(expected, footprint);
        Assert.Equal(expected, PathFootprint.Cells([], [north, south], Side, Side));
    }

    [Fact]
    public void FootprintWithAnEmptyAxis_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => PathFootprint.Cells([], [[]], Side, Side));
    }

    private static GridCell[] Resolve(params Mm2[] polyline) => GridResolve.PolylineCells(polyline, Side, Side);

    // Corners, grid lines and centres are frequent, which is where the order and the repeats can go wrong.
    private static Mm2 RandomPoint(Random random, int cells) =>
        random.Next(2) == 0
            ? new(random.Next(cells * 2) * CellMm / 2, random.Next(cells * 2) * CellMm / 2)
            : new(random.Next(cells * CellMm), random.Next(cells * CellMm));

    // Brute force: a segment touches a closed square if their boxes meet and the corners of the square are
    // not all on the same side of its line. In cell index order.
    private static List<GridCell> Touched(Mm2 from, Mm2 to)
    {
        var cells = new List<GridCell>();
        for (var z = 0; z < Side; z++)
        {
            for (var x = 0; x < Side; x++)
            {
                long west = x * CellMm, east = west + CellMm, north = z * CellMm, south = north + CellMm;
                if (Math.Max(from.X, to.X) < west || Math.Min(from.X, to.X) > east
                    || Math.Max(from.Z, to.Z) < north || Math.Min(from.Z, to.Z) > south)
                {
                    continue;
                }

                long SideOf(long px, long pz) =>
                    Math.Sign(((to.X - (long)from.X) * (pz - from.Z)) - ((to.Z - (long)from.Z) * (px - from.X)));

                var sides = SideOf(west, north) + SideOf(east, north) + SideOf(west, south) + SideOf(east, south);
                if (Math.Abs(sides) < 4)
                {
                    cells.Add(new(x, z));
                }
            }
        }

        return cells;
    }

    private static Mm2[] ZigZag(int vertices) =>
        [.. Enumerable.Range(0, vertices).Select(i => new Mm2(i * 3000, i % 2 == 0 ? 1000 : 7000))];

    private static long AllocatedBytes(Mm2[] polyline)
    {
        const int Columns = 10_000;
        var before = GC.GetAllocatedBytesForCurrentThread();
        GridResolve.PolylineCells(polyline, Columns, Side);

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    // A test shape: the rounding of the corners does not matter here.
    private static Mm2[] Strip(Mm2 from, Mm2 to, int width)
    {
        double dx = to.X - from.X, dz = to.Z - from.Z;
        var scale = width / 2d / Math.Sqrt((dx * dx) + (dz * dz));
        var (offsetX, offsetZ) = ((int)Math.Round(-dz * scale), (int)Math.Round(dx * scale));

        return
        [
            new(from.X + offsetX, from.Z + offsetZ),
            new(to.X + offsetX, to.Z + offsetZ),
            new(to.X - offsetX, to.Z - offsetZ),
            new(from.X - offsetX, from.Z - offsetZ),
        ];
    }

    private static GridCell[] Expand(CellRowRun[] runs) =>
        [.. runs.SelectMany(run => Enumerable
            .Range(run.FirstX, run.LastX - run.FirstX + 1)
            .Select(x => new GridCell(x, run.Row)))];

    private static int CountReachableByTheSides(GridCell[] cells)
    {
        var pending = cells.ToHashSet();
        var queue = new Queue<GridCell>([cells[0]]);
        pending.Remove(cells[0]);
        var reached = 0;
        while (queue.TryDequeue(out var cell))
        {
            reached++;
            GridCell[] sides =
                [new(cell.X - 1, cell.Z), new(cell.X + 1, cell.Z), new(cell.X, cell.Z - 1), new(cell.X, cell.Z + 1)];
            foreach (var next in sides)
            {
                if (pending.Remove(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return reached;
    }
}
