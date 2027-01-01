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
/// Takes the relief chunks the replica received to the drawn terrain, a capped batch per frame (ADR-0017 D3), and with
/// a <see cref="TerrainColourFeed"/> the colours of the substrate in sight too. Heights and colours are read from the
/// replica at upload time, so a chunk that waited goes up with its newest version.
/// </summary>
public sealed class TerrainUploadPump
{
    private readonly MirrorLayer<int> _relief;
    private readonly UploadLimits _limits;
    private readonly UploadLayout _layout;
    private readonly TerrainColourFeed? _colours;
    private readonly PaintColour[] _chunkColours = [];
    private UploadScheduler _scheduler;
    private int _chunkFramesSinceMipmaps;

    public TerrainUploadPump(MirrorLayer<int> relief, UploadLimits limits, UploadLayout layout)
    {
        ArgumentNullException.ThrowIfNull(relief);
        ThrowIfNotOfTheLayout(relief, layout, nameof(relief));

        (_relief, _limits, _layout) = (relief, limits, layout);
        _scheduler = new UploadScheduler(limits, layout);
    }

    public TerrainUploadPump(
        MirrorLayer<int> relief, UploadLimits limits, UploadLayout layout, TerrainColourFeed colours)
        : this(relief, limits, layout)
    {
        ArgumentNullException.ThrowIfNull(colours);
        ThrowIfNotOfTheLayout(colours.Substrate, layout, nameof(colours));

        _colours = colours;
        _chunkColours = new PaintColour[ChunkDeltaSet.ValuesPerChunk];
    }

    /// <summary>What is drawn instead of the replica; none draws it as it is.</summary>
    public IDrawnGround? Drawn { get; set; }

    /// <summary>The handler of <see cref="ViewMirror.ChunkApplied"/>; chunks of other layers are not the pump's.</summary>
    public void OnChunkApplied(LayerId layer, int chunkIndex)
    {
        if (layer == _relief.Id || layer == _colours?.Substrate.Id)
        {
            _scheduler.MarkDirty(chunkIndex);
        }
    }

    /// <summary>Whether chunks wait to go up or colour mipmaps wait to be rebuilt.</summary>
    public bool HasPendingWork => _scheduler.DirtyCount > 0 || (_colours?.Target.HasStaleColourMipmaps ?? false);

    /// <summary>Forgets what waits: for when the whole replica has just been drawn, outside the cap.</summary>
    public void Clear()
    {
        _scheduler = new UploadScheduler(_limits, _layout);
        _chunkFramesSinceMipmaps = 0;
    }

    /// <summary>
    /// Spends one frame: on the colour mipmaps when they are due (see <see cref="IsMipmapFrameDue"/>), which uploads no
    /// chunk, or else on a batch of chunks, committed once; nothing is committed without chunks.
    /// </summary>
    /// <returns>How many chunks went up.</returns>
    public int UploadFrame(in UploadFocus focus, ITerrainUploadTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (IsMipmapFrameDue())
        {
            _colours!.Target.RefreshColourMipmaps(_limits.ColourMipmapRegionsPerFrameMax);
            _chunkFramesSinceMipmaps = 0;
            return 0;
        }

        var batch = _scheduler.NextBatch(in focus);
        foreach (var chunk in batch)
        {
            var heights = _relief.Chunk(chunk);
            target.UploadChunk(chunk, Drawn is null ? heights : Drawn.HeightsOf(chunk, heights));
            if (_colours is not null)
            {
                UploadColoursOf(chunk, _colours);
            }
        }

        if (batch.Length > 0)
        {
            target.CommitUploads();
            _chunkFramesSinceMipmaps++;
        }

        return batch.Length;
    }

    // Mipmaps wait for the chunks to drain, but never longer than the interval of chunk frames in a row, so the far
    // colour is not left behind for the whole of a long job (ADR-0017 D3, story 037-2).
    private bool IsMipmapFrameDue()
    {
        if (_colours is null || !_colours.Target.HasStaleColourMipmaps)
        {
            _chunkFramesSinceMipmaps = 0;
            return false;
        }

        return _scheduler.DirtyCount == 0 || _chunkFramesSinceMipmaps >= _limits.ColourMipmapIntervalFrames - 1;
    }

    private void UploadColoursOf(int chunk, TerrainColourFeed feed)
    {
        var substrates = feed.Substrate.Chunk(chunk);
        for (var cell = 0; cell < substrates.Length; cell++)
        {
            _chunkColours[cell] = feed.Palette.ColourOf(substrates[cell]);
        }

        Drawn?.Recolour(chunk, _chunkColours);
        feed.Target.UploadColours(chunk, _chunkColours);
    }

    private static void ThrowIfNotOfTheLayout(MirrorLayer layer, UploadLayout layout, string parameter)
    {
        if (layer.ChunkCount != layout.ChunksX * layout.ChunksZ)
        {
            throw new ArgumentException(
                $"Layer {layer.Id.Value} has {layer.ChunkCount} chunks, not the {layout.ChunksX} × {layout.ChunksZ} of the layout.",
                parameter);
        }
    }
}
