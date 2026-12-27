using System;

namespace TheGrass.Presentation.View;

/// <summary>Where one block of a chunk goes: its layer and its first texel inside it.</summary>
public readonly record struct GreeneryBlock(int Layer, int CellX, int CellZ);

/// <summary>
/// Where the grass of each cell sits in the textures of the card (story 032): one square layer for each region of the
/// drawn grid, row by row, with the green cover and then the dry one in each texel. The margin past the map repeats the
/// nearest edge cell, as the heights do (D125). The layers are kept here and sized once, so writing never allocates.
/// </summary>
public sealed class GreeneryTextureSlots
{
    /// <summary>Two bytes a texel: the green cover and then the dry one.</summary>
    public const int BytesPerTexel = 2;

    private readonly TerrainRenderGrid _grid;
    private readonly int _chunkSide;
    private readonly int _chunkCount;
    private readonly byte[][] _layers;
    private readonly bool[] _changed;
    private readonly byte[] _scratchGreen;
    private readonly byte[] _scratchDry;

    /// <exception cref="ArgumentException">The map or the region is not whole chunks.</exception>
    public GreeneryTextureSlots(TerrainHeightLayout layout, int regionSizeCells)
    {
        _grid = new TerrainRenderGrid(layout, regionSizeCells);
        _chunkSide = layout.ChunkSideCells;
        _chunkCount = (layout.WidthCells / _chunkSide) * (layout.HeightCells / _chunkSide);
        RegionSizeCells = regionSizeCells;
        _layers = new byte[_grid.RegionsX * _grid.RegionsZ][];
        for (var layer = 0; layer < _layers.Length; layer++)
        {
            _layers[layer] = new byte[regionSizeCells * regionSizeCells * BytesPerTexel];
        }

        _changed = new bool[_layers.Length];
        _scratchGreen = new byte[_chunkSide * _chunkSide];
        _scratchDry = new byte[_chunkSide * _chunkSide];
    }

    /// <summary>One layer for each region, in row-major order of regions.</summary>
    public int LayerCount => _layers.Length;

    /// <summary>The side of a layer, in texels: one for each cell of the region.</summary>
    public int RegionSizeCells { get; }

    public int ChunkCount => throw new NotImplementedException();

    public int BlockSideCells => throw new NotImplementedException();

    public byte[] BlockTexels => throw new NotImplementedException();

    public int BlockCountOf(int chunkIndex) => throw new NotImplementedException();

    public GreeneryBlock BlockOf(int chunkIndex, int ordinal, ReadOnlySpan<byte> green, ReadOnlySpan<byte> dry) =>
        throw new NotImplementedException();

    public void RequireSameMap(GreeneryReplica replica) => throw new NotImplementedException();

    /// <summary>Puts the two grasses of a chunk (row by row) in their texels.</summary>
    public void Write(int chunkIndex, ReadOnlySpan<byte> green, ReadOnlySpan<byte> dry)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(chunkIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(chunkIndex, _chunkCount);
        CheckCells(green.Length, nameof(green));
        CheckCells(dry.Length, nameof(dry));

        for (var ordinal = 0; ordinal < _grid.BlockCountOf(chunkIndex); ordinal++)
        {
            var block = _grid.BlockOf(chunkIndex, ordinal);
            _grid.FillBlock<byte>(chunkIndex, in block, green, _scratchGreen);
            _grid.FillBlock<byte>(chunkIndex, in block, dry, _scratchDry);
            CopyBlock(in block);
        }
    }

    /// <summary>Writes every chunk the replica holds, as a build does: the grass it already has stays on screen.</summary>
    /// <exception cref="ArgumentException">The replica is not of this map.</exception>
    public void WriteAll(GreeneryReplica replica)
    {
        if (replica.Green.ChunkCount != _chunkCount || replica.Dry.ChunkCount != _chunkCount)
        {
            throw new ArgumentException($"The layers of grass do not have the {_chunkCount} chunks of the map.", nameof(replica));
        }

        for (var chunk = 0; chunk < _chunkCount; chunk++)
        {
            Write(chunk, replica.Green.Chunk(chunk), replica.Dry.Chunk(chunk));
        }
    }

    /// <summary>The texels of a layer, owned by this object.</summary>
    public byte[] TexelsOf(int layer) => _layers[layer];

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

    private void CopyBlock(in RenderBlock block)
    {
        var layer = (block.RegionZ * _grid.RegionsX) + block.RegionX;
        var texels = _layers[layer];
        for (var z = 0; z < _chunkSide; z++)
        {
            var offset = (((block.CellZ + z) * RegionSizeCells) + block.CellX) * BytesPerTexel;
            for (var x = 0; x < _chunkSide; x++)
            {
                texels[offset + (x * BytesPerTexel)] = _scratchGreen[(z * _chunkSide) + x];
                texels[offset + (x * BytesPerTexel) + 1] = _scratchDry[(z * _chunkSide) + x];
            }
        }

        _changed[layer] = true;
    }

    private void CheckCells(int length, string name)
    {
        if (length != _scratchGreen.Length)
        {
            throw new ArgumentException($"A chunk has {_scratchGreen.Length} cells of grass, not {length}.", name);
        }
    }
}
