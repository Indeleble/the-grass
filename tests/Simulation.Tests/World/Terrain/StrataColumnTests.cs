using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terrain;

// The column of strata of a cell and the sparse pile of fills (ADR-0008 D3 and D9).
public class StrataColumnTests
{
    private const int ChunkSide = 16;
    private const int Width = 3 * ChunkSide;
    private const int Height = 2 * ChunkSide;
    private const int Cells = Width * Height;

    // The levels of the worked example of ADR-0008 D3, in units of 0.1 mm.
    private const int Reference = 100_000;
    private const int BottomTop = 97_000;
    private const int FullTopLayer = Reference - BottomTop;

    private const byte Top = 0;
    private const byte Bottom = 1;
    private const byte Rock = 2;
    private const byte Earth = 3;

    private static readonly GridShape Shape = new(Width, Height, ChunkSide);

    private static T[] Fill<T>(T value) => Enumerable.Repeat(value, Cells).ToArray();

    private static FillStratumRow Row(int cell, int thickness, byte substrate = Earth, bool hasSoil = false) =>
        new(new CellIndex(cell), substrate, thickness, hasSoil);

    // A flat map where only the given cell has been dug or filled.
    private static InitialTerrain Terrain(int cell = 0, int surface = Reference, params FillStratumRow[] fills)
    {
        var surfaces = Fill(Reference);
        surfaces[cell] = surface;

        return new InitialTerrain
        {
            Shape = Shape,
            SubstrateIds = ["substrate.top", "substrate.bottom", "substrate.rock", "substrate.earth"],
            Surface = surfaces,
            ReferenceSurface = Fill(Reference),
            TopLayerSubstrate = Fill(Top),
            BottomSubstrate = Fill(Bottom),
            BottomTop = Fill(BottomTop),
            Occupancy = Fill((byte)0),
            FillStrata = fills,
        };
    }

    private static List<FillStratumRow> RowsOf(TerrainGrid grid, int chunk)
    {
        var rows = new List<FillStratumRow>();
        foreach (var row in grid.FillStrata(new TerrainChunk(chunk)))
        {
            rows.Add(row);
        }

        return rows;
    }

    [Theory]
    [InlineData(Reference, FullTopLayer, BottomTop)]
    [InlineData(98_000, 1000, BottomTop)]
    [InlineData(BottomTop + 1, 1, BottomTop)]
    [InlineData(BottomTop, 0, BottomTop)]
    [InlineData(BottomTop - 1, 0, BottomTop - 1)]
    [InlineData(-5000, 0, -5000)]
    public void Column_WithoutFills_ShowsWhatIsLeftOfTheOriginalMaterial(int surface, int topLayer, int bottomTop)
    {
        var grid = new TerrainGrid(Terrain(cell: 0, surface));

        var column = grid.Column(new CellIndex(0));

        Assert.Equal(0, column.FillCount);
        Assert.Equal(Top, column.TopLayerSubstrate);
        Assert.Equal(topLayer, column.TopLayerThickness);
        Assert.Equal(Bottom, column.BottomSubstrate);
        Assert.Equal(new Elevation(bottomTop), column.BottomTop);
    }

    [Fact]
    public void Column_WithAFillOverADugCell_DoesNotBringBackWhatWasDug()
    {
        var grid = new TerrainGrid(Terrain(cell: 0, surface: 103_000, Row(0, 5000)));

        var column = grid.Column(new CellIndex(0));

        Assert.Equal(1, column.FillCount);
        Assert.Equal(Row(0, 5000), column.FillFromTop(0));
        Assert.Equal(1000, column.TopLayerThickness);
        Assert.Equal(new Elevation(BottomTop), column.BottomTop);
    }

    [Fact]
    public void Column_WithAFillOverADugBottomLayer_KeepsItsLowerTop()
    {
        var grid = new TerrainGrid(Terrain(cell: 0, surface: 101_000, Row(0, 5000)));

        var column = grid.Column(new CellIndex(0));

        Assert.Equal(0, column.TopLayerThickness);
        Assert.Equal(new Elevation(96_000), column.BottomTop);
    }

    [Fact]
    public void Column_ListsTheFillsFromTopToBottom()
    {
        var lower = Row(0, 2000, Rock);
        var middle = Row(0, 300, Earth, hasSoil: true);
        var upper = Row(0, 700);
        var grid = new TerrainGrid(Terrain(cell: 0, surface: Reference + 3000, lower, middle, upper));

        var column = grid.Column(new CellIndex(0));

        Assert.Equal(3, column.FillCount);
        Assert.Equal(upper, column.FillFromTop(0));
        Assert.Equal(middle, column.FillFromTop(1));
        Assert.Equal(lower, column.FillFromTop(2));
        Assert.Equal(FullTopLayer, column.TopLayerThickness);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void FillFromTop_OutsideThePile_IsRefused(int depth)
    {
        var grid = new TerrainGrid(Terrain(cell: 0, surface: Reference + 700, Row(0, 700)));

        Assert.Throws<ArgumentOutOfRangeException>(() => _ = grid.Column(new CellIndex(0)).FillFromTop(depth));
    }

    // An outcrop: rock resting on its base, which is the F3 reference of the cell, and no layer under it.
    [Fact]
    public void Column_OfAnOutcrop_HasItsRockInThePileAndNoTopLayerUnderIt()
    {
        const int outcrop = 5;
        var terrain = Terrain(cell: outcrop, surface: Reference + 20_000, Row(outcrop, 20_000, Rock));
        var bottomTops = Fill(BottomTop);
        bottomTops[outcrop] = Reference;
        var grid = new TerrainGrid(terrain with { BottomTop = bottomTops });

        var column = grid.Column(new CellIndex(outcrop));

        Assert.Equal(1, column.FillCount);
        Assert.Equal(Row(outcrop, 20_000, Rock), column.FillFromTop(0));
        Assert.Equal(0, column.TopLayerThickness);
        Assert.Equal(new Elevation(Reference), column.BottomTop);
        Assert.Equal(0, grid.Column(new CellIndex(outcrop + 1)).FillCount);
        Assert.Equal(FullTopLayer, grid.Column(new CellIndex(outcrop + 1)).TopLayerThickness);
    }

    // Chunk 0 holds the cells 0 to 15 of each of its sixteen rows.
    [Fact]
    public void FillStrata_OfRowsGivenInAnyCellOrder_ComeByCellAndFromBottomToTop()
    {
        const int lastOfFirstRow = ChunkSide - 1;
        const int lastCellOfChunk = (lastOfFirstRow * Width) + ChunkSide - 1;
        // Strata of one cell alternate, since two equal ones that touch are one row.
        FillStratumRow[] expected =
        [
            Row(0, 10), Row(0, 20, hasSoil: true), Row(lastOfFirstRow, 30), Row(Width, 40),
            Row(Width, 50, hasSoil: true), Row(Width, 60), Row(lastCellOfChunk, 70),
        ];
        int[][] cellOrders = [[0, 1, 2, 3, 4, 5, 6], [6, 3, 2, 4, 0, 5, 1], [3, 0, 4, 6, 1, 5, 2]];

        foreach (var order in cellOrders)
        {
            var given = order.Select(index => expected[index]).ToArray();
            var grid = new TerrainGrid(Terrain(cell: 0, surface: Reference, given));

            Assert.Equal(expected, RowsOf(grid, 0));
        }
    }

    // Chunk 0 and chunk 1 share the rows of cells; chunk 4 is the second of the second row of chunks.
    [Theory]
    [InlineData(0, new[] { 0, Width + ChunkSide - 1 })]
    [InlineData(1, new[] { ChunkSide, Width + ChunkSide })]
    [InlineData(2, new int[0])]
    [InlineData(4, new[] { (ChunkSide * Width) + ChunkSide })]
    [InlineData(5, new[] { Cells - 1 })]
    public void FillStrata_OfAChunk_AreOnlyThoseOfItsCells(int chunk, int[] cells)
    {
        int[] filled =
        [
            0, ChunkSide, Width + ChunkSide - 1, Width + ChunkSide, (ChunkSide * Width) + ChunkSide, Cells - 1,
        ];
        var grid = new TerrainGrid(Terrain(cell: 0, surface: Reference, [.. filled.Select(cell => Row(cell, 1))]));

        Assert.Equal(cells.Select(cell => Row(cell, 1)), RowsOf(grid, chunk));
    }

    [Fact]
    public void FillStrata_OfAMapWithoutFills_AreNone()
    {
        Assert.Empty(RowsOf(new TerrainGrid(Terrain()), 0));
    }

    [Fact]
    public void FillStrata_BeyondTheMap_AreRefused()
    {
        var grid = new TerrainGrid(Terrain());

        Assert.Throws<ArgumentOutOfRangeException>(() => RowsOf(grid, Shape.ChunkCount));
    }

    [Fact]
    public void ChangingTheSourceRows_DoesNotChangeTheGrid()
    {
        FillStratumRow[] given = [Row(0, 700)];
        var grid = new TerrainGrid(Terrain(cell: 0, surface: Reference + 700, given));

        given[0] = Row(1, 900);

        Assert.Equal([Row(0, 700)], RowsOf(grid, 0));
    }

    [Theory]
    [InlineData(Cells, 1, Earth)]
    [InlineData(0, 0, Earth)]
    [InlineData(0, -1, Earth)]
    [InlineData(0, 1, 4)]
    public void FillRowThatDoesNotFitTheTerrain_IsRefused(int cell, int thickness, byte substrate)
    {
        var terrain = Terrain(cell: 0, surface: Reference, Row(cell, thickness, substrate));

        Assert.Throws<ArgumentException>(() => new TerrainGrid(terrain));
    }
}
