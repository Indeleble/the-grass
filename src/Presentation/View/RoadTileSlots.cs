using System;
using System.Globalization;

namespace TheGrass.Presentation.View;

/// <summary>
/// Which layer of the road texture array holds the tile of each view chunk (story 023b, field contract point 1): a free
/// layer for a chunk that gets a tile, the same one while it keeps it, and back to the free list when it loses it. The
/// arrays are sized once, so handing out layers never allocates.
/// </summary>
public sealed class RoadTileSlots
{
    /// <summary>The layer of a chunk without a tile.</summary>
    public const int NoLayer = -1;

    // A universal unit conversion: the view measures its cells in metres, the field its chunks in millimetres.
    private const double MillimetresPerMetre = 1000;

    private readonly int[] _layerOfChunk;
    // A stack, so that a freed layer is the next one handed out.
    private readonly int[] _freeLayers;
    private readonly Action<string> _diagnostics;
    private int _freeCount;
    private int _droppedSinceCommit;

    public RoadTileSlots(int chunkCount, int layersMax, Action<string> diagnostics)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(layersMax);
        ArgumentNullException.ThrowIfNull(diagnostics);

        _layerOfChunk = new int[chunkCount];
        Array.Fill(_layerOfChunk, NoLayer);
        _freeLayers = new int[layersMax];
        for (var layer = 0; layer < layersMax; layer++)
        {
            _freeLayers[layer] = layersMax - 1 - layer;
        }

        _freeCount = layersMax;
        _diagnostics = diagnostics;
    }

    /// <summary>How many tiles did not fit since the build.</summary>
    public int DroppedTotal { get; private set; }

    public int LayerOf(int chunkIndex)
    {
        CheckChunk(chunkIndex);
        return _layerOfChunk[chunkIndex];
    }

    /// <summary>Gives the chunk its layer, or a free one; a tile that does not fit is counted and gets none.</summary>
    /// <returns>False when every layer is taken by another chunk.</returns>
    public bool TryAssign(int chunkIndex, out int layer)
    {
        CheckChunk(chunkIndex);
        layer = _layerOfChunk[chunkIndex];
        if (layer != NoLayer)
        {
            return true;
        }

        if (_freeCount == 0)
        {
            _droppedSinceCommit++;
            DroppedTotal++;
            return false;
        }

        layer = _freeLayers[--_freeCount];
        _layerOfChunk[chunkIndex] = layer;
        return true;
    }

    /// <summary>Frees the layer of the chunk, if it had one.</summary>
    /// <returns>The freed layer, or <see cref="NoLayer"/>.</returns>
    public int Release(int chunkIndex)
    {
        CheckChunk(chunkIndex);
        var layer = _layerOfChunk[chunkIndex];
        if (layer != NoLayer)
        {
            _layerOfChunk[chunkIndex] = NoLayer;
            _freeLayers[_freeCount++] = layer;
        }

        return layer;
    }

    /// <summary>Ends a commit: the tiles dropped since the last one go to the diagnostics in one line.</summary>
    public void EndCommit()
    {
        if (_droppedSinceCommit == 0)
        {
            return;
        }

        _diagnostics(string.Create(
            CultureInfo.InvariantCulture,
            $"road field: {_droppedSinceCommit} tiles did not fit in the {_freeLayers.Length} resident layers ({DroppedTotal} since the build)"));
        _droppedSinceCommit = 0;
    }

    /// <summary>The layers of a view of the given layout, whose chunks the road field must share.</summary>
    /// <exception cref="ArgumentException">The map is not whole chunks, or the field cuts it into chunks of another side.</exception>
    public static RoadTileSlots ForView(TerrainHeightLayout layout, RoadFieldSettings field, int layersMax, Action<string> diagnostics)
    {
        if (layout.WidthCells % layout.ChunkSideCells != 0 || layout.HeightCells % layout.ChunkSideCells != 0)
        {
            throw new ArgumentException(
                $"A map of {layout.WidthCells} x {layout.HeightCells} cells is not whole chunks of {layout.ChunkSideCells}.", nameof(layout));
        }

        var viewChunkSideMm = (int)Math.Round(layout.ChunkSideCells * (double)layout.CellSideMetres * MillimetresPerMetre);
        if (viewChunkSideMm != field.ChunkSideMm)
        {
            throw new ArgumentException(
                $"The view's chunks are {viewChunkSideMm} mm a side and the road field's {field.ChunkSideMm} mm: the tiles would land on other chunks.",
                nameof(field));
        }

        var chunkCount = (layout.WidthCells / layout.ChunkSideCells) * (layout.HeightCells / layout.ChunkSideCells);
        return new RoadTileSlots(chunkCount, layersMax, diagnostics);
    }

    /// <summary>What the view throws when it is asked for road tiles and was not built, or was built without roads.</summary>
    public static InvalidOperationException NotBuiltError(bool viewBuilt) => viewBuilt
        ? new("The terrain view was built without roads: give TerrainBuildSource.Roads to write road tiles.")
        : new("The terrain view has not been built.");

    private void CheckChunk(int chunkIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(chunkIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(chunkIndex, _layerOfChunk.Length);
    }
}
