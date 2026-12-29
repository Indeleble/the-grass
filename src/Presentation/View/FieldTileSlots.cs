using System;
using System.Globalization;

namespace TheGrass.Presentation.View;

/// <summary>
/// Which layer of the texture array of a drawn field (the roads, what has been dug) holds the tile of each view chunk
/// (story 023b, field contract point 1): a free layer for a chunk that gets a tile, the same one while it keeps it, and
/// back to the free list when it loses it. The arrays are sized once, so handing out layers never allocates.
/// </summary>
public sealed class FieldTileSlots
{
    /// <summary>The layer of a chunk without a tile.</summary>
    public const int NoLayer = -1;

    // A universal unit conversion: the view measures its cells in metres, the field its chunks in millimetres.
    private const double MillimetresPerMetre = 1000;

    private readonly int[] _layerOfChunk;
    // A stack, so that a freed layer is the next one handed out.
    private readonly int[] _freeLayers;
    private readonly string _field;
    private readonly Action<string> _diagnostics;
    private int _freeCount;
    private int _droppedSinceCommit;

    /// <param name="chunkCount">The chunks of the view.</param>
    /// <param name="layersMax">The layers of the array.</param>
    /// <param name="field">The name of the field in the diagnostics.</param>
    /// <param name="diagnostics">Where the tiles that did not fit are told.</param>
    public FieldTileSlots(int chunkCount, int layersMax, string field, Action<string> diagnostics)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(layersMax);
        ArgumentException.ThrowIfNullOrEmpty(field);
        ArgumentNullException.ThrowIfNull(diagnostics);

        _layerOfChunk = new int[chunkCount];
        Array.Fill(_layerOfChunk, NoLayer);
        _freeLayers = new int[layersMax];
        for (var layer = 0; layer < layersMax; layer++)
        {
            _freeLayers[layer] = layersMax - 1 - layer;
        }

        _freeCount = layersMax;
        _field = field;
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
            $"{_field} field: {_droppedSinceCommit} tiles did not fit in the {_freeLayers.Length} resident layers ({DroppedTotal} since the build)"));
        _droppedSinceCommit = 0;
    }

    /// <summary>The layers of a view of the given layout, whose chunks the field must share.</summary>
    /// <exception cref="ArgumentException">The map is not whole chunks, or the field cuts it into chunks of another side.</exception>
    public static FieldTileSlots ForView(
        TerrainHeightLayout layout, int fieldChunkSideMm, int layersMax, string field, Action<string> diagnostics)
    {
        if (layout.WidthCells % layout.ChunkSideCells != 0 || layout.HeightCells % layout.ChunkSideCells != 0)
        {
            throw new ArgumentException(
                $"A map of {layout.WidthCells} x {layout.HeightCells} cells is not whole chunks of {layout.ChunkSideCells}.", nameof(layout));
        }

        var viewChunkSideMm = ChunkSideMm(layout);
        if (viewChunkSideMm != fieldChunkSideMm)
        {
            throw new ArgumentException(
                $"The view's chunks are {viewChunkSideMm} mm a side and the {field} field's {fieldChunkSideMm} mm: the tiles would land on other chunks.",
                nameof(fieldChunkSideMm));
        }

        var chunkCount = (layout.WidthCells / layout.ChunkSideCells) * (layout.HeightCells / layout.ChunkSideCells);
        return new FieldTileSlots(chunkCount, layersMax, field, diagnostics);
    }

    /// <summary>The side of a chunk of the view, in the millimetres of the fields.</summary>
    public static int ChunkSideMm(TerrainHeightLayout layout) =>
        (int)Math.Round(layout.ChunkSideCells * (double)layout.CellSideMetres * MillimetresPerMetre);

    /// <summary>What the view throws when it is asked for tiles of a field and was not built, or was built without it.</summary>
    /// <param name="viewBuilt">Whether the view was built.</param>
    /// <param name="source">The member of the build source that brings the field.</param>
    public static InvalidOperationException NotBuiltError(bool viewBuilt, string source) => viewBuilt
        ? new($"The terrain view was built without TerrainBuildSource.{source}: give it to write its tiles.")
        : new("The terrain view has not been built.");

    private void CheckChunk(int chunkIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(chunkIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(chunkIndex, _layerOfChunk.Length);
    }
}
