using System;

namespace TheGrass.Presentation.View;

/// <summary>A block of the drawn grid as big as a chunk: the region that holds it and its first cell inside that region.</summary>
public readonly record struct RenderBlock(int RegionX, int RegionZ, int CellX, int CellZ);

/// <summary>
/// The grid the terrain engine draws: whole regions that cover the map from its origin (D125). The cells past the map
/// take the height of its nearest edge cell, so a chunk on the far edges also fills the margin that lies beyond it.
/// </summary>
public sealed class TerrainRenderGrid
{
    private readonly int _chunkSide;
    private readonly int _regionSide;
    private readonly int _chunksX;
    private readonly int _chunksZ;
    private readonly int _blocksX;
    private readonly int _blocksZ;

    /// <exception cref="ArgumentException">The map or the region is not whole chunks.</exception>
    public TerrainRenderGrid(TerrainHeightLayout layout, int regionSizeCells)
    {
        var side = layout.ChunkSideCells;
        if (!IsWholeChunks(layout.WidthCells, side) || !IsWholeChunks(layout.HeightCells, side) || !IsWholeChunks(regionSizeCells, side))
        {
            throw new ArgumentException(
                $"A map of {layout.WidthCells} × {layout.HeightCells} cells and regions of {regionSizeCells} are not whole chunks of {side}.");
        }

        (_chunkSide, _regionSide) = (side, regionSizeCells);
        (_chunksX, _chunksZ) = (layout.WidthCells / side, layout.HeightCells / side);
        RegionsX = RegionsToCover(layout.WidthCells, regionSizeCells);
        RegionsZ = RegionsToCover(layout.HeightCells, regionSizeCells);
        (_blocksX, _blocksZ) = (RegionsX * regionSizeCells / side, RegionsZ * regionSizeCells / side);
        DrawOffsetMetres = layout.CellSideMetres / 2f;
    }

    public int RegionsX { get; }

    public int RegionsZ { get; }

    /// <summary>
    /// What the drawn ground moves on X and on Z. The engine puts each height point on a corner of its cell and it
    /// belongs at the centre (ADR-0017 D2).
    /// </summary>
    public float DrawOffsetMetres { get; }

    /// <summary>How many blocks take their heights from the chunk: its own and, on the far edges, those of the margin.</summary>
    public int BlockCountOf(int chunkIndex) => ColumnsOf(chunkIndex % _chunksX) * RowsOf(chunkIndex / _chunksX);

    /// <param name="ordinal">From 0 to <see cref="BlockCountOf"/>, excluded; 0 is the block of the chunk itself.</param>
    public RenderBlock BlockOf(int chunkIndex, int ordinal)
    {
        var columns = ColumnsOf(chunkIndex % _chunksX);
        var cellX = ((chunkIndex % _chunksX) + (ordinal % columns)) * _chunkSide;
        var cellZ = ((chunkIndex / _chunksX) + (ordinal / columns)) * _chunkSide;
        return new RenderBlock(cellX / _regionSide, cellZ / _regionSide, cellX % _regionSide, cellZ % _regionSide);
    }

    /// <summary>Writes the heights of one block of the chunk, row by row.</summary>
    public void FillBlock(int chunkIndex, in RenderBlock block, ReadOnlySpan<int> chunk, Span<int> destination) =>
        FillBlock<int>(chunkIndex, in block, chunk, destination);

    /// <summary>Writes the colours of one block of the chunk, row by row, with the same rule as the heights.</summary>
    public void FillColourBlock(int chunkIndex, in RenderBlock block, ReadOnlySpan<PaintColour> chunk, Span<PaintColour> destination) =>
        FillBlock<PaintColour>(chunkIndex, in block, chunk, destination);

    /// <summary>The same rule for any value of the cells.</summary>
    internal void FillBlock<T>(int chunkIndex, in RenderBlock block, ReadOnlySpan<T> chunk, Span<T> destination)
    {
        var offsetX = (block.RegionX * _regionSide) + block.CellX - (chunkIndex % _chunksX * _chunkSide);
        var offsetZ = (block.RegionZ * _regionSide) + block.CellZ - (chunkIndex / _chunksX * _chunkSide);
        var last = _chunkSide - 1;
        for (var z = 0; z < _chunkSide; z++)
        {
            var row = Math.Min(offsetZ + z, last) * _chunkSide;
            for (var x = 0; x < _chunkSide; x++)
            {
                destination[(z * _chunkSide) + x] = chunk[row + Math.Min(offsetX + x, last)];
            }
        }
    }

    private static bool IsWholeChunks(int cells, int side) => cells > 0 && side > 0 && cells % side == 0;

    /// <summary>Whole regions that cover a side of the map, in whatever unit both lengths are given.</summary>
    internal static int RegionsToCover(int side, int regionSide) => (side + regionSide - 1) / regionSide;

    private int ColumnsOf(int chunkX) => chunkX == _chunksX - 1 ? _blocksX - chunkX : 1;

    private int RowsOf(int chunkZ) => chunkZ == _chunksZ - 1 ? _blocksZ - chunkZ : 1;
}
