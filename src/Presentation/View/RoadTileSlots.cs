using System;

namespace TheGrass.Presentation.View;

/// <summary>
/// Which layer of the road texture array holds the tile of each view chunk (story 023b, field contract point 1): a free
/// layer for a chunk that gets a tile, the same one while it keeps it, and back to the free list when it loses it.
/// </summary>
public sealed class RoadTileSlots
{
    /// <summary>The layer of a chunk without a tile.</summary>
    public const int NoLayer = -1;

    public RoadTileSlots(int chunkCount, int layersMax, Action<string> diagnostics)
    {
        throw new NotImplementedException();
    }

    /// <summary>How many tiles did not fit since the build.</summary>
    public int DroppedTotal => throw new NotImplementedException();

    public int LayerOf(int chunkIndex) => throw new NotImplementedException();

    /// <summary>Gives the chunk its layer, or a free one; a tile that does not fit is counted and gets none.</summary>
    /// <returns>False when every layer is taken by another chunk.</returns>
    public bool TryAssign(int chunkIndex, out int layer) => throw new NotImplementedException();

    /// <summary>Frees the layer of the chunk, if it had one.</summary>
    /// <returns>The freed layer, or <see cref="NoLayer"/>.</returns>
    public int Release(int chunkIndex) => throw new NotImplementedException();

    /// <summary>Ends a commit: the tiles dropped since the last one go to the diagnostics in one line.</summary>
    public void EndCommit() => throw new NotImplementedException();

    /// <summary>What the view throws when it is asked for road tiles and was built without roads.</summary>
    public static InvalidOperationException NotBuiltError() => new();
}
