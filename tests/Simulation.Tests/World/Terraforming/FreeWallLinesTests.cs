using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

/// <summary>Story herramientas-de-trazado 088d: from the line drawn for a free wall to its lines.</summary>
public class FreeWallLinesTests
{
    private const int Side = 64;
    private const int CellMm = GridResolve.CellSizeMm;
    private const byte Stone = 1;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);
    private static readonly Elevation Crown = new(100);

    [Fact]
    public void Of_AStraightStretch_IsOneLineWithItsCellsCrownLengthAndEnds()
    {
        var line = Assert.Single(Of([Centre(10, 20), Centre(19, 20)]));

        Assert.Equal(Enumerable.Range(10, 10).Select(x => Cell(x, 20)), line.Cells);
        Assert.Equal((Stone, Crown, null), (line.Material, line.FlatCrown, line.HeightUnits));
        Assert.Equal(9 * CellMm, line.LengthMm);
        Assert.Equal(new WallStretch(Centre(10, 20), Centre(19, 20)), line.Line);
    }

    // The nearest of the eight to the perpendicular; both senses of a face are the same wall.
    [Theory]
    [InlineData(0, StepDirection.North)]
    [InlineData(22, StepDirection.North)]
    [InlineData(23, StepDirection.NorthEast)]
    [InlineData(30, StepDirection.NorthEast)]
    [InlineData(45, StepDirection.NorthEast)]
    [InlineData(67, StepDirection.NorthEast)]
    [InlineData(68, StepDirection.West)]
    [InlineData(90, StepDirection.West)]
    [InlineData(112, StepDirection.West)]
    [InlineData(113, StepDirection.NorthWest)]
    [InlineData(135, StepDirection.NorthWest)]
    [InlineData(157, StepDirection.NorthWest)]
    [InlineData(158, StepDirection.North)]
    public void Of_AStretch_FacesTheNearestOfTheEightToItsPerpendicular(int degrees, StepDirection facing)
    {
        var start = Centre(32, 32);

        Assert.Equal(Axis(facing), Axis(Assert.Single(Of([start, At(start, degrees)])).Facing));
        Assert.Equal(Axis(facing), Axis(Assert.Single(Of([start, At(start, degrees + 180)])).Facing));
    }

    // Side by side, so that no water passes between two cells on a diagonal.
    [Theory]
    [InlineData(30)]
    [InlineData(45)]
    [InlineData(210)]
    [InlineData(300)]
    public void Of_AnObliqueStretch_GoesFromOneEndToTheOtherWithoutADiagonalGap(int degrees)
    {
        var start = new Mm2((32 * CellMm) + 700, (32 * CellMm) + 900);
        var end = At(start, degrees);

        var line = Assert.Single(Of([start, end]));

        Assert.Equal(CellOf(start), line.Cells[0]);
        Assert.Equal(CellOf(end), line.Cells[^1]);
        Assert.InRange(line.LengthMm!.Value, 19_998, 20_002);
        Assert.All(line.Cells.Zip(line.Cells.Skip(1)), pair => Assert.Equal(1, Steps(pair.First, pair.Second)));
        AssertCanBeSent([line]);
    }

    [Fact]
    public void Of_AnL_LeavesTheCornerToItsFirstStretch()
    {
        var lines = Of([Centre(10, 20), Centre(15, 20), Centre(15, 26)]);

        Assert.Equal(2, lines.Length);
        Assert.Equal(Enumerable.Range(10, 6).Select(x => Cell(x, 20)), lines[0].Cells);
        Assert.Equal(Enumerable.Range(21, 6).Select(z => Cell(15, z)), lines[1].Cells);
        Assert.NotEqual(Axis(lines[0].Facing), Axis(lines[1].Facing));
        Assert.Equal(6 * CellMm, lines[1].LengthMm);
        Assert.Equal(new WallStretch(Centre(15, 20), Centre(15, 26)), lines[1].Line);
        AssertCanBeSent(lines);
    }

    // Two lines, each up to the edge of the shared cell: the metres of that cell are of the first wall.
    [Fact]
    public void Of_TwoStrokesThatCross_LeavesTheSharedCellToTheFirstAndPartsTheSecond()
    {
        var taken = new HashSet<CellIndex>();

        var first = Of([Centre(10, 20), Centre(20, 20)], taken);
        var second = Of([Centre(15, 15), Centre(15, 25)], taken);

        Assert.Contains(Cell(15, 20), Assert.Single(first).Cells);
        Assert.Equal(2, second.Length);
        Assert.Equal(Enumerable.Range(15, 5).Select(z => Cell(15, z)), second[0].Cells);
        Assert.Equal(Enumerable.Range(21, 5).Select(z => Cell(15, z)), second[1].Cells);
        var x = Centre(15, 15).X;
        Assert.Equal(new WallStretch(Centre(15, 15), new Mm2(x, 20 * CellMm)), second[0].Line);
        Assert.Equal(new WallStretch(new Mm2(x, 21 * CellMm), Centre(15, 25)), second[1].Line);
        Assert.All(second, line => Assert.Equal(9_000, line.LengthMm));
        AssertCanBeSent([.. first, .. second]);
    }

    // Drawn again to make it longer, either way round: only the new cell, with the line inside it.
    [Theory]
    [InlineData(10, 21)]
    [InlineData(21, 10)]
    public void Of_AStrokeOverAnother_IsOnlyThePartOfItsOwnCells(int fromX, int toX)
    {
        var taken = new HashSet<CellIndex>();
        Of([Centre(10, 20), Centre(20, 20)], taken);

        var line = Assert.Single(Of([Centre(fromX, 20), Centre(toX, 20)], taken));

        Assert.Equal([Cell(21, 20)], line.Cells);
        Assert.Equal(CellMm / 2, line.LengthMm);
        Mm2 edge = new(21 * CellMm, Centre(21, 20).Z);
        Assert.Equal(
            fromX < toX ? new WallStretch(edge, Centre(21, 20)) : new WallStretch(Centre(21, 20), edge), line.Line);
    }

    // The own cell between two of another wall that the line only grazes at a corner is still walled.
    [Fact]
    public void Of_AnOwnCellTheLineOnlyTouchesAtACorner_KeepsAMillimetreOfIt()
    {
        var taken = new HashSet<CellIndex> { Cell(19, 19), Cell(20, 20), Cell(20, 19) };

        var lines = Of([Centre(19, 19), Centre(20, 20)], taken);

        Assert.Equal([Cell(19, 20)], Assert.Single(lines).Cells);
        AssertCanBeSent(lines);
    }

    [Fact]
    public void Of_ALineThatComesBackOverItself_HoldsEachCellOnce()
    {
        var lines = Of([Centre(10, 20), Centre(20, 20), Centre(12, 20), Centre(12, 24), Centre(10, 20)]);

        AssertCanBeSent(lines);
        Assert.Equal(3, lines.Length);
    }

    // Whatever is drawn, the walls are never longer than the line, and no cell of it stays open.
    [Fact]
    public void Of_AnyStrokes_WallEveryCellWithoutMeasuringMoreThanWasDrawn()
    {
        var random = new Random(88);
        for (var plan = 0; plan < 500; plan++)
        {
            var taken = new HashSet<CellIndex>();
            var lines = new List<WallLine>();
            for (var stroke = 0; stroke < 3; stroke++)
            {
                Mm2[] points = [.. Enumerable.Range(0, 3).Select(_ => new Mm2(random.Next(20_000), random.Next(20_000)))];
                var own = Of([.. points], taken);
                lines.AddRange(own);

                var drawn = points.Zip(points.Skip(1), (from, to) => BranchAxis.LengthBetween(from, to)).Sum();
                Assert.InRange(own.Sum(line => (long)line.LengthMm!.Value), 0, drawn + (own.Length * 2));
                Assert.All(GridResolve.PolylineCells(points, Side, Side), cell => Assert.Contains(Shape.IndexOf(cell), taken));
            }

            AssertCanBeSent([.. lines]);
        }
    }

    // Under a millimetre per cell there is no line to share out.
    [Theory]
    [InlineData]
    [InlineData(500, 500)]
    [InlineData(500, 500, 500, 500)]
    [InlineData(2_000, 2_000, 2_001, 2_001)]
    public void Of_ALineWithoutLength_IsNoWall(params int[] coordinates) =>
        Assert.Empty(Of([.. coordinates.Chunk(2).Select(point => new Mm2(point[0], point[1]))]));

    // A bend a few millimetres after another keeps the rest of the wall.
    [Fact]
    public void Of_AStretchTooShortForItsCells_IsLeftOutAndTheOthersStay()
    {
        var (corner, next) = (new Mm2(20 * CellMm, 20 * CellMm), new Mm2((20 * CellMm) + 1, (20 * CellMm) + 1));

        var lines = Of([Centre(10, 19), corner, next, Centre(30, 21)]);

        Assert.Equal(2, lines.Length);
        AssertCanBeSent(lines);
    }

    [Fact]
    public void Of_ADefaultLine_IsNoWall() => Assert.Empty(Of(default));

    private static ImmutableArray<WallLine> Of(ImmutableArray<Mm2> points, HashSet<CellIndex>? taken = null) =>
        FreeWallLines.Of(points, Shape, Stone, Crown, taken ?? []);

    private static void AssertCanBeSent(ImmutableArray<WallLine> lines) =>
        Assert.Null(ConfirmWorkOrderCommand.CheckShape(new ConfirmWorkOrderCommand([], lines)));

    // Twenty metres away.
    private static Mm2 At(Mm2 from, int degrees)
    {
        var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
        return new(from.X + (int)Math.Round(20_000 * cos), from.Z + (int)Math.Round(20_000 * sin));
    }

    private static (int X, int Z) Axis(StepDirection facing)
    {
        var (x, z) = StepGeometry.Offset(facing);
        return x < 0 || (x == 0 && z < 0) ? (-x, -z) : (x, z);
    }

    private static int Steps(CellIndex from, CellIndex to) =>
        Math.Abs((from.Value % Side) - (to.Value % Side)) + Math.Abs((from.Value / Side) - (to.Value / Side));

    private static Mm2 Centre(int x, int z) => new((x * CellMm) + (CellMm / 2), (z * CellMm) + (CellMm / 2));

    private static CellIndex CellOf(Mm2 point) => Cell(point.X / CellMm, point.Z / CellMm);

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);
}
