using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>Where the heights of the chunks go to be drawn.</summary>
public interface ITerrainUploadTarget
{
    /// <summary>Writes the heights of one chunk (0.1 mm units, row by row); it shows after <see cref="CommitUploads"/>.</summary>
    void UploadChunk(int chunkIndex, ReadOnlySpan<int> heights);

    /// <summary>Makes every chunk written since the last commit visible, in this frame.</summary>
    void CommitUploads();
}

/// <summary>
/// Takes the relief chunks the replica received to the drawn terrain, a capped batch per frame (ADR-0017 D3). The
/// heights are read from the replica at upload time, so a chunk that waited goes up with its newest version.
/// </summary>
public sealed class TerrainUploadPump
{
    private readonly MirrorLayer<int> _relief;
    private readonly UploadLimits _limits;
    private readonly UploadLayout _layout;
    private UploadScheduler _scheduler;

    public TerrainUploadPump(MirrorLayer<int> relief, UploadLimits limits, UploadLayout layout)
    {
        ArgumentNullException.ThrowIfNull(relief);
        if (relief.ChunkCount != layout.ChunksX * layout.ChunksZ)
        {
            throw new ArgumentException(
                $"The relief has {relief.ChunkCount} chunks, not the {layout.ChunksX} × {layout.ChunksZ} of the layout.",
                nameof(relief));
        }

        (_relief, _limits, _layout) = (relief, limits, layout);
        _scheduler = new UploadScheduler(limits, layout);
    }

    public TerrainUploadPump(
        MirrorLayer<int> relief, UploadLimits limits, UploadLayout layout, TerrainColourFeed colours)
        : this(relief, limits, layout)
    {
    }

    /// <summary>The handler of <see cref="ViewMirror.ChunkApplied"/>; chunks of other layers are not the pump's.</summary>
    public void OnChunkApplied(LayerId layer, int chunkIndex)
    {
        if (layer == _relief.Id)
        {
            _scheduler.MarkDirty(chunkIndex);
        }
    }

    /// <summary>Forgets what waits: for when the whole replica has just been drawn, outside the cap.</summary>
    public void Clear() => _scheduler = new UploadScheduler(_limits, _layout);

    /// <summary>Uploads the batch of one frame and commits it once; nothing is committed without chunks.</summary>
    /// <returns>How many chunks went up.</returns>
    public int UploadFrame(in UploadFocus focus, ITerrainUploadTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        var batch = _scheduler.NextBatch(in focus);
        foreach (var chunk in batch)
        {
            target.UploadChunk(chunk, _relief.Chunk(chunk));
        }

        if (batch.Length > 0)
        {
            target.CommitUploads();
        }

        return batch.Length;
    }
}
