using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>The replica of the two layers of grass.</summary>
public readonly record struct GreeneryReplica(MirrorLayer<byte> Green, MirrorLayer<byte> Dry);

/// <summary>
/// Takes the grass chunks the replica received to the painted terrain, a capped batch per frame with a quota of its own,
/// apart from that of relief and substrate (ADR-0017 D3, R21). Both layers of a chunk are read at upload time, so a chunk
/// that waited goes up once, with its newest version.
/// </summary>
public sealed class GreeneryFeed
{
    private readonly GreeneryReplica _replica;
    private readonly IGreeneryTarget _target;
    private readonly UploadLimits _limits;
    private readonly UploadLayout _layout;
    private UploadScheduler _scheduler;

    /// <param name="replica">The replica the chunks are read from.</param>
    /// <param name="limits">The caps of the green; those of the colour mipmaps play no part.</param>
    /// <param name="layout">How the chunks group into regions.</param>
    /// <param name="target">Where the chunks go.</param>
    public GreeneryFeed(GreeneryReplica replica, UploadLimits limits, UploadLayout layout, IGreeneryTarget target)
    {
        ArgumentNullException.ThrowIfNull(replica.Green, nameof(replica));
        ArgumentNullException.ThrowIfNull(replica.Dry, nameof(replica));
        ArgumentNullException.ThrowIfNull(target);
        var chunks = layout.ChunksX * layout.ChunksZ;
        if (replica.Green.ChunkCount != chunks || replica.Dry.ChunkCount != chunks)
        {
            throw new ArgumentException(
                $"The layers of grass do not have the {layout.ChunksX} × {layout.ChunksZ} chunks of the layout.",
                nameof(replica));
        }

        (_replica, _target, _limits, _layout) = (replica, target, limits, layout);
        _scheduler = new UploadScheduler(limits, layout);
    }

    /// <summary>What is drawn instead of the replica; none draws it as it is.</summary>
    public IDrawnGround? Drawn { get; init; }

    /// <summary>Whether any chunk still waits to go up.</summary>
    public bool HasPendingWork => _scheduler.DirtyCount > 0;

    /// <summary>Forgets what waits: for when the whole replica has just been drawn, outside the cap.</summary>
    public void Clear() => _scheduler = new UploadScheduler(_limits, _layout);

    /// <summary>The handler of <see cref="ViewMirror.ChunkApplied"/>; chunks of other layers are not the queue's.</summary>
    public void OnChunkApplied(LayerId layer, int chunkIndex)
    {
        if (layer == _replica.Green.Id || layer == _replica.Dry.Id)
        {
            _scheduler.MarkDirty(chunkIndex);
        }
    }

    /// <summary>Spends one frame on a batch of chunks, committed once; nothing is committed without chunks.</summary>
    /// <returns>How many chunks went up.</returns>
    public int UploadFrame(in UploadFocus focus)
    {
        var batch = _scheduler.NextBatch(in focus);
        foreach (var chunk in batch)
        {
            var green = _replica.Green.Chunk(chunk);
            var dry = _replica.Dry.Chunk(chunk);
            Drawn?.Regrass(chunk, ref green, ref dry);
            _target.UploadGreenery(chunk, green, dry);
        }

        if (batch.Length > 0)
        {
            _target.CommitGreenery();
        }

        return batch.Length;
    }
}
