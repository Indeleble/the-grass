using System;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.Terrain;

// How the cells of the map fill the grid of whole regions that the terrain engine draws (D125).
public class TerrainRenderGridTests
{
    private const int ChunkSide = 16;
    private const int RealMapCells = 2000;

    [Theory]
    [InlineData(256, 8)]
    [InlineData(512, 4)]
    [InlineData(1024, 2)]
    [InlineData(2048, 1)]
    public void TheRealMap_IsDrawnOverAGridOf2048Cells(int regionSizeCells, int regionsPerSide)
    {
        var grid = new TerrainRenderGrid(LayoutOf(RealMapCells, RealMapCells), regionSizeCells);

        Assert.Equal((regionsPerSide, regionsPerSide), (grid.RegionsX, grid.RegionsZ));
    }

    [Theory]
    [InlineData(RealMapCells, RealMapCells, 1024, 2048, 2048)]
    [InlineData(2048, 2048, 1024, 2048, 2048)]
    [InlineData(80, 48, 64, 128, 64)]
    public void EveryCellOfTheGrid_IsWrittenOnce_WithTheHeightOfTheNearestMapCell(
        int mapWidth, int mapHeight, int regionSizeCells, int gridWidth, int gridHeight)
    {
        var grid = new TerrainRenderGrid(LayoutOf(mapWidth, mapHeight), regionSizeCells);
        var drawn = new int[gridWidth * gridHeight];
        Array.Fill(drawn, -1);

        var rewritten = DrawEveryChunk(grid, mapWidth, mapHeight, regionSizeCells, drawn, gridWidth);

        Assert.Equal(0, rewritten);
        for (var z = 0; z < gridHeight; z++)
        {
            for (var x = 0; x < gridWidth; x++)
            {
                var expected = HeightOf(Math.Min(x, mapWidth - 1), Math.Min(z, mapHeight - 1));
                if (drawn[(z * gridWidth) + x] != expected)
                {
                    Assert.Fail($"Cell ({x}, {z}) holds {drawn[(z * gridWidth) + x]}, not {expected}.");
                }
            }
        }
    }

    [Theory]
    [InlineData(RealMapCells, RealMapCells, 1024, 2048, 2048)]
    [InlineData(80, 48, 64, 128, 64)]
    public void EveryCellOfTheGrid_IsPainted_WithTheColourOfTheNearestMapCell(
        int mapWidth, int mapHeight, int regionSizeCells, int gridWidth, int gridHeight)
    {
        var grid = new TerrainRenderGrid(LayoutOf(mapWidth, mapHeight), regionSizeCells);
        var painted = new PaintColour[gridWidth * gridHeight];
        var chunk = new PaintColour[ChunkSide * ChunkSide];
        var block = new PaintColour[ChunkSide * ChunkSide];
        var chunksX = mapWidth / ChunkSide;
        for (var index = 0; index < chunksX * (mapHeight / ChunkSide); index++)
        {
            for (var cell = 0; cell < chunk.Length; cell++)
            {
                chunk[cell] = ColourOf((index % chunksX * ChunkSide) + (cell % ChunkSide), (index / chunksX * ChunkSide) + (cell / ChunkSide));
            }

            for (var n = 0; n < grid.BlockCountOf(index); n++)
            {
                var place = grid.BlockOf(index, n);
                grid.FillColourBlock(index, in place, chunk, block);
                for (var cell = 0; cell < block.Length; cell++)
                {
                    var x = (place.RegionX * regionSizeCells) + place.CellX + (cell % ChunkSide);
                    var z = (place.RegionZ * regionSizeCells) + place.CellZ + (cell / ChunkSide);
                    painted[(z * gridWidth) + x] = block[cell];
                }
            }
        }

        for (var z = 0; z < gridHeight; z++)
        {
            for (var x = 0; x < gridWidth; x++)
            {
                var expected = ColourOf(Math.Min(x, mapWidth - 1), Math.Min(z, mapHeight - 1));
                if (painted[(z * gridWidth) + x] != expected)
                {
                    Assert.Fail($"Cell ({x}, {z}) is {painted[(z * gridWidth) + x]}, not {expected}.");
                }
            }
        }
    }

    // Different for neighbouring cells, so a colour copied from the wrong place shows.
    private static PaintColour ColourOf(int x, int z) => new((byte)(x % 251), (byte)(z % 241), (byte)((x + z) % 239));

    // The map is 5 × 3 chunks and the grid 8 × 4: three chunks of margin to the east and one to the south.
    [Theory]
    [InlineData(0, 1)]
    [InlineData(4, 4)]
    [InlineData(10, 2)]
    [InlineData(14, 8)]
    public void AChunk_FillsItsOwnBlockAndTheMarginItIsNearestTo(int chunkIndex, int blocks)
    {
        var grid = new TerrainRenderGrid(LayoutOf(80, 48), 64);

        Assert.Equal(blocks, grid.BlockCountOf(chunkIndex));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-64)]
    [InlineData(40)]
    public void ARegionThatIsNotWholeChunks_IsRejected(int regionSizeCells)
    {
        Assert.Throws<ArgumentException>(() => new TerrainRenderGrid(LayoutOf(80, 48), regionSizeCells));
    }

    [Theory]
    [InlineData(70, 48)]
    [InlineData(80, 40)]
    [InlineData(0, 48)]
    public void AMapThatIsNotWholeChunks_IsRejected(int width, int height)
    {
        Assert.Throws<ArgumentException>(() => new TerrainRenderGrid(LayoutOf(width, height), 64));
    }

    private static TerrainHeightLayout LayoutOf(int width, int height) => new(width, height, ChunkSide, 2f);

    // Different for every cell of the largest map here, so a cell copied from the wrong place shows.
    private static int HeightOf(int x, int z) => (z * 4096) + x;

    private static int DrawEveryChunk(
        TerrainRenderGrid grid, int mapWidth, int mapHeight, int regionSizeCells, int[] drawn, int gridWidth)
    {
        var chunk = new int[ChunkSide * ChunkSide];
        var block = new int[ChunkSide * ChunkSide];
        var chunksX = mapWidth / ChunkSide;
        var rewritten = 0;
        for (var index = 0; index < chunksX * (mapHeight / ChunkSide); index++)
        {
            for (var cell = 0; cell < chunk.Length; cell++)
            {
                chunk[cell] = HeightOf((index % chunksX * ChunkSide) + (cell % ChunkSide), (index / chunksX * ChunkSide) + (cell / ChunkSide));
            }

            for (var n = 0; n < grid.BlockCountOf(index); n++)
            {
                var place = grid.BlockOf(index, n);
                grid.FillBlock(index, in place, chunk, block);
                for (var cell = 0; cell < block.Length; cell++)
                {
                    var x = (place.RegionX * regionSizeCells) + place.CellX + (cell % ChunkSide);
                    var z = (place.RegionZ * regionSizeCells) + place.CellZ + (cell / ChunkSide);
                    rewritten += drawn[(z * gridWidth) + x] == -1 ? 0 : 1;
                    drawn[(z * gridWidth) + x] = block[cell];
                }
            }
        }

        return rewritten;
    }
}
