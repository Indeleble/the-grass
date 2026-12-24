using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

public sealed class StrokeBandTests
{
    private const int Side = 32;
    private const int Cell = GridResolve.CellSizeMm;
    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 32);

    [Fact]
    public void Polygons_AtABend_CloseTheOuterSideWithATriangle()
    {
        Mm2[] axis = [new(10000, 10000), new(20000, 10000), new(20000, 20000)];

        var polygons = StrokeBand.Polygons(axis, 6000);

        // Two rectangles and the triangle: the vertex of the axis and the two outer corners.
        Assert.Equal(3, polygons.Length);
        Assert.Contains(polygons, polygon => polygon.Length == 3
            && polygon.Contains(new Mm2(20000, 10000))
            && polygon.Contains(new Mm2(20000, 7000))
            && polygon.Contains(new Mm2(23000, 10000)));
    }

    [Fact]
    public void Cells_AtABend_IncludeTheOuterCornerCellThatTheRectanglesLeaveOut()
    {
        Mm2[] axis = [new(10000, 10000), new(20000, 10000), new(20000, 20000)];
        var corner = Shape.IndexOf(new GridCell(10, 4));

        var withoutBevel = PathFootprint.Cells(
            [.. StrokeBand.Rectangles(axis, 6000)], ReadOnlySpan<Mm2[]>.Empty, Side, Side);

        Assert.DoesNotContain(withoutBevel, run => run.Row == 4 && run.FirstX <= 10 && run.LastX >= 10);
        Assert.Contains(corner, StrokeBand.Cells(axis, 6000, Shape));
    }

    [Theory]
    [InlineData(11000, 1)]
    [InlineData(10000, 2)]
    public void Cells_OfAStraightStrokeAsWideAsACell_HaveOneOrTwoRowsAccordingToTheOffsetWithoutGaps(
        int axisZ, int expectedRows)
    {
        Mm2[] axis = [new(10000, axisZ), new(30000, axisZ)];

        var cells = StrokeBand.Cells(axis, Cell, Shape);

        var byRow = cells.Select(index => Shape.CellAt(index)).GroupBy(cell => cell.Z).ToArray();
        Assert.Equal(expectedRows, byRow.Length);
        Assert.All(byRow, row => Assert.Equal(row.Max(cell => cell.X) - row.Min(cell => cell.X) + 1, row.Count()));
    }

    [Theory]
    [InlineData(10000, 2)]
    [InlineData(11000, 2)]
    public void Cells_OfAStraightStrokeTwoCellsWide_HaveTwoRowsWhateverTheOffset(int axisZ, int expectedRows)
    {
        Mm2[] axis = [new(10000, axisZ), new(30000, axisZ)];

        var cells = StrokeBand.Cells(axis, 2 * Cell, Shape);

        Assert.Equal(expectedRows, cells.Select(index => Shape.CellAt(index).Z).Distinct().Count());
    }

    [Fact]
    public void Cells_AreInAscendingOrderWithoutRepeats()
    {
        Mm2[] axis = [new(10000, 10000), new(20000, 10000), new(20000, 20000), new(10000, 20000)];

        var cells = StrokeBand.Cells(axis, 6000, Shape);

        Assert.Equal(cells.Distinct().OrderBy(index => index.Value), cells);
    }

    [Fact]
    public void Cells_OutsideTheMap_AreCutOff()
    {
        Mm2[] axis = [new(-20000, 10000), new(10000, 10000)];

        var cells = StrokeBand.Cells(axis, 4000, Shape);

        Assert.NotEmpty(cells);
        Assert.All(cells, index => Assert.InRange(Shape.CellAt(index).X, 0, Side - 1));
    }

    [Fact]
    public void Cells_OfADegenerateAxis_AreNone()
    {
        Assert.Empty(StrokeBand.Cells(ReadOnlyMemory<Mm2>.Empty, 4000, Shape));
        Assert.Empty(StrokeBand.Cells(new Mm2[] { new(10000, 10000) }, 4000, Shape));
        Assert.Empty(StrokeBand.Cells(new Mm2[] { new(10000, 10000), new(10000, 10000) }, 4000, Shape));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2000)]
    public void AWidthThatIsNotPositive_Throws(int widthMm)
    {
        Mm2[] axis = [new(10000, 10000), new(20000, 10000)];

        Assert.Throws<ArgumentOutOfRangeException>(() => StrokeBand.Polygons(axis, widthMm));
        Assert.Throws<ArgumentOutOfRangeException>(() => StrokeBand.Cells(axis, widthMm, Shape));
    }
}
