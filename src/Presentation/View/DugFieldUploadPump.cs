using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.View;

/// <summary>A field of tiles, by view chunk, that the pump takes to the terrain.</summary>
public interface IDugTileSource
{
    /// <returns>The tile of a chunk; null where nothing comes near.</returns>
    DugFieldTile? TileOf(int chunkIndex);
}

/// <summary>Where the tiles of the field of what has been dug go to be drawn on the terrain.</summary>
public interface IDugFieldTarget
{
    /// <summary>Writes the tile of one view chunk; it shows after <see cref="CommitDugTiles"/>.</summary>
    /// <returns>False when there is no room for one tile more: nothing is written.</returns>
    bool WriteDugTile(int chunkIndex, DugFieldTile tile);

    /// <summary>Takes away the tile of a chunk with nothing dug near it any more; it shows after the commit.</summary>
    /// <returns>True when that made room for another tile.</returns>
    bool RemoveDugTile(int chunkIndex);

    /// <summary>Makes every tile written or removed since the last commit visible, in this frame.</summary>
    void CommitDugTiles();
}

/// <summary>
/// Takes the tiles that <see cref="DugField.Update"/> says have changed to the drawn terrain, a capped batch per frame
/// (ADR-0017 D3). A tile is read at upload time, so one that waited goes up newest; one that does not fit is tried again
/// when another leaves room.
/// </summary>
public sealed class DugFieldUploadPump
{
    private readonly int _tilesPerFrameMax;
    private readonly Queue<int> _waiting = new();
    private readonly bool[] _isWaiting;
    // The chunks whose tile did not fit, once each.
    private readonly Queue<int> _refused = new();
    private readonly bool[] _isRefused;

    public DugFieldUploadPump(int chunkCount, int tilesPerFrameMax)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tilesPerFrameMax);

        _tilesPerFrameMax = tilesPerFrameMax;
        _isWaiting = new bool[chunkCount];
        _isRefused = new bool[chunkCount];
    }

    /// <summary>Queues the chunks the field changed; one that already waits keeps its place.</summary>
    public void Mark(IReadOnlyList<int> chunks)
    {
        ArgumentNullException.ThrowIfNull(chunks);
        // By index: a 'foreach' over the interface would allocate an enumerator on the frames with nothing to mark.
        for (var i = 0; i < chunks.Count; i++)
        {
            Enqueue(chunks[i]);
        }
    }

    /// <summary>Uploads the batch of one frame and commits it once; nothing is committed without tiles.</summary>
    /// <returns>How many chunks were taken from the queue.</returns>
    public int UploadFrame(IDugTileSource field, IDugFieldTarget target)
    {
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(target);
        var uploaded = 0;
        while (uploaded < _tilesPerFrameMax && _waiting.TryDequeue(out var chunk))
        {
            _isWaiting[chunk] = false;
            Upload(chunk, field, target);
            uploaded++;
        }

        if (uploaded > 0)
        {
            target.CommitDugTiles();
        }

        return uploaded;
    }

    private void Upload(int chunk, IDugTileSource field, IDugFieldTarget target)
    {
        if (field.TileOf(chunk) is not { } tile)
        {
            if (target.RemoveDugTile(chunk))
            {
                RetryRefused();
            }
        }
        else if (!target.WriteDugTile(chunk, tile) && !_isRefused[chunk])
        {
            _isRefused[chunk] = true;
            _refused.Enqueue(chunk);
        }
    }

    // All of them, and not one per tile freed: some may have nothing dug any more and would waste the room.
    private void RetryRefused()
    {
        while (_refused.TryDequeue(out var chunk))
        {
            _isRefused[chunk] = false;
            Enqueue(chunk);
        }
    }

    private void Enqueue(int chunk)
    {
        if (!_isWaiting[chunk])
        {
            _isWaiting[chunk] = true;
            _waiting.Enqueue(chunk);
        }
    }
}
