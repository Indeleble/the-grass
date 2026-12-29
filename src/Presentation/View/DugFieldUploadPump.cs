using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.View;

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
/// (ADR-0017 D3). A tile is read at upload time, so one that waited goes up newest.
/// </summary>
public sealed class DugFieldUploadPump
{
    private readonly int _tilesPerFrameMax;
    private readonly Queue<int> _waiting = new();
    private readonly bool[] _isWaiting;

    public DugFieldUploadPump(int chunkCount, int tilesPerFrameMax)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tilesPerFrameMax);

        _tilesPerFrameMax = tilesPerFrameMax;
        _isWaiting = new bool[chunkCount];
    }

    /// <summary>Queues the chunks the field changed; one that already waits keeps its place.</summary>
    public void Mark(IReadOnlyList<int> chunks)
    {
        ArgumentNullException.ThrowIfNull(chunks);
        // By index: a 'foreach' over the interface would allocate an enumerator on the frames with nothing to mark.
        for (var i = 0; i < chunks.Count; i++)
        {
            if (!_isWaiting[chunks[i]])
            {
                _isWaiting[chunks[i]] = true;
                _waiting.Enqueue(chunks[i]);
            }
        }
    }

    /// <summary>Uploads the batch of one frame and commits it once; nothing is committed without tiles.</summary>
    /// <returns>How many tiles were written or removed.</returns>
    public int UploadFrame(DugField field, IDugFieldTarget target)
    {
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(target);
        var uploaded = 0;
        while (uploaded < _tilesPerFrameMax && _waiting.TryDequeue(out var chunk))
        {
            _isWaiting[chunk] = false;
            if (field.TileOf(chunk) is { } tile)
            {
                target.WriteDugTile(chunk, tile);
            }
            else
            {
                target.RemoveDugTile(chunk);
            }

            uploaded++;
        }

        if (uploaded > 0)
        {
            target.CommitDugTiles();
        }

        return uploaded;
    }
}
