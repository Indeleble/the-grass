using System;

namespace TheGrass.Presentation.View;

/// <summary>Where one block of a chunk goes: its layer and its first texel inside it.</summary>
public readonly record struct GreeneryBlock(int Layer, int CellX, int CellZ);

/// <summary>
/// Where the grass of each cell sits in the textures of the card (story 032): one square layer for each region of the
/// drawn grid, row by row, with the green cover and then the dry one in each texel. The margin past the map repeats the
/// nearest edge cell, as the heights do (D125). It hands out one block at a time, in a buffer made once, so writing
/// never allocates; the layers themselves live on the engine side.
/// </summary>
public sealed class GreeneryTextureSlots
{
    /// <summary>Two bytes a texel: the green cover and then the dry one.</summary>
    public const int BytesPerTexel = 2;

    private readonly TerrainRenderGrid _grid;
    private readonly bool[] _changed;
    private readonly byte[] _scratchGreen;
    private readonly byte[] _scratchDry;

    /// <exception cref="ArgumentException">The map or the region is not whole chunks.</exception>
    public GreeneryTextureSlots(TerrainHeightLayout layout, int regionSizeCells)
    {
        _grid = new TerrainRenderGrid(layout, regionSizeCells);
        BlockSideCells = layout.ChunkSideCells;
        ChunkCount = (layout.WidthCells / BlockSideCells) * (layout.HeightCells / BlockSideCells);
        RegionSizeCells = regionSizeCells;
        _changed = new bool[_grid.RegionsX * _grid.RegionsZ];
        _scratchGreen = new byte[BlockSideCells * BlockSideCells];
        _scratchDry = new byte[BlockSideCells * BlockSideCells];
        BlockTexels = new byte[BlockSideCells * BlockSideCells * BytesPerTexel];
    }

    /// <summary>One layer for each region, in row-major order of regions.</summary>
    public int LayerCount => _changed.Length;

    /// <summary>The side of a layer, in texels: one for each cell of the region.</summary>
    public int RegionSizeCells { get; }

    /// <summary>The chunks of the map.</summary>
    public int ChunkCount { get; }

    /// <summary>The side of a block, in texels: that of a chunk.</summary>
    public int BlockSideCells { get; }

    /// <summary>The texels of the last block asked for, row by row; owned by this object.</summary>
    public byte[] BlockTexels { get; }

    /// <summary>How many blocks take their grass from the chunk: its own and, on the far edges, those of the margin.</summary>
    public int BlockCountOf(int chunkIndex)
    {
        CheckChunk(chunkIndex);
        return _grid.BlockCountOf(chunkIndex);
    }

    /// <summary>
    /// Puts the two grasses of a chunk (row by row) for one of its blocks in <see cref="BlockTexels"/>, and notes its
    /// layer as written.
    /// </summary>
    /// <param name="ordinal">From 0 to <see cref="BlockCountOf"/>, excluded.</param>
    public GreeneryBlock BlockOf(int chunkIndex, int ordinal, ReadOnlySpan<byte> green, ReadOnlySpan<byte> dry)
    {
        CheckChunk(chunkIndex);
        CheckCells(green.Length, nameof(green));
        CheckCells(dry.Length, nameof(dry));

        var block = _grid.BlockOf(chunkIndex, ordinal);
        _grid.FillBlock<byte>(chunkIndex, in block, green, _scratchGreen);
        _grid.FillBlock<byte>(chunkIndex, in block, dry, _scratchDry);
        for (var cell = 0; cell < _scratchGreen.Length; cell++)
        {
            BlockTexels[cell * BytesPerTexel] = _scratchGreen[cell];
            BlockTexels[(cell * BytesPerTexel) + 1] = _scratchDry[cell];
        }

        var layer = (block.RegionZ * _grid.RegionsX) + block.RegionX;
        _changed[layer] = true;
        return new GreeneryBlock(layer, block.CellX, block.CellZ);
    }

    /// <exception cref="ArgumentException">The replica is not of this map.</exception>
    public void RequireSameMap(GreeneryReplica replica)
    {
        if (replica.Green.ChunkCount != ChunkCount || replica.Dry.ChunkCount != ChunkCount)
        {
            throw new ArgumentException($"The layers of grass do not have the {ChunkCount} chunks of the map.", nameof(replica));
        }
    }

    /// <summary>Whether the layer was written since the last time it was asked about.</summary>
    public bool TakeChanged(int layer)
    {
        var changed = _changed[layer];
        _changed[layer] = false;
        return changed;
    }

    /// <summary>What the view throws when it is asked for greenery and was not built, or was built without it.</summary>
    public static InvalidOperationException NotBuiltError(bool viewBuilt) => viewBuilt
        ? new("The terrain view was built without greenery: give TerrainBuildSource.Greenery to write it.")
        : new("The terrain view has not been built.");

    private void CheckChunk(int chunkIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(chunkIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(chunkIndex, ChunkCount);
    }

    private void CheckCells(int length, string name)
    {
        if (length != _scratchGreen.Length)
        {
            throw new ArgumentException($"A chunk has {_scratchGreen.Length} cells of grass, not {length}.", name);
        }
    }
}
