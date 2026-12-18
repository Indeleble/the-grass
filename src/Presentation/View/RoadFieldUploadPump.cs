using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.View;

/// <summary>
/// Takes the road tiles that <see cref="RoadFieldTracker"/> marked to the drawn terrain, a capped batch per frame
/// (ADR-0017 D3). A tile is made at upload time from the sections of that frame, so one that waited goes up newest.
/// </summary>
public sealed class RoadFieldUploadPump
{
    private readonly RoadFieldSettings _settings;
    private readonly int _chunksX;
    private readonly int _tilesPerFrameMax;
    private readonly Queue<int> _waiting = new();
    private readonly bool[] _isWaiting;

    public RoadFieldUploadPump(RoadFieldSettings settings, int chunksX, int chunksZ, int tilesPerFrameMax)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunksX);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunksZ);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tilesPerFrameMax);

        (_settings, _chunksX, _tilesPerFrameMax) = (settings, chunksX, tilesPerFrameMax);
        _isWaiting = new bool[chunksX * chunksZ];
    }

    /// <summary>Queues the chunks the tracker marked; one that already waits keeps its place.</summary>
    public void Mark(IReadOnlyList<int> chunks)
    {
        ArgumentNullException.ThrowIfNull(chunks);
        foreach (var chunk in chunks)
        {
            if (!_isWaiting[chunk])
            {
                _isWaiting[chunk] = true;
                _waiting.Enqueue(chunk);
            }
        }
    }

    /// <summary>Uploads the batch of one frame and commits it once; nothing is committed without tiles.</summary>
    /// <returns>How many tiles were written or removed.</returns>
    public int UploadFrame(IReadOnlyList<RoadFieldSection> sections, IRoadFieldTarget target)
    {
        ArgumentNullException.ThrowIfNull(sections);
        ArgumentNullException.ThrowIfNull(target);
        var uploaded = 0;
        while (uploaded < _tilesPerFrameMax && _waiting.TryDequeue(out var chunk))
        {
            _isWaiting[chunk] = false;
            Upload(chunk, sections, target);
            uploaded++;
        }

        if (uploaded > 0)
        {
            target.CommitTiles();
        }

        return uploaded;
    }

    private void Upload(int chunk, IReadOnlyList<RoadFieldSection> sections, IRoadFieldTarget target)
    {
        var tile = RoadFieldTile.Generate(_settings, chunk % _chunksX, chunk / _chunksX, sections);
        if (tile is null)
        {
            target.RemoveTile(chunk);
        }
        else
        {
            target.WriteTile(chunk, tile);
        }
    }
}
