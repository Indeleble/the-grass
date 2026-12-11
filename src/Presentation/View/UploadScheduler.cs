using System;

namespace TheGrass.Presentation.View;

/// <summary>The caps of one frame: regions touched and chunks uploaded (ADR-0017 D3).</summary>
public readonly record struct UploadLimits(int RegionsPerFrameMax, int UploadsPerFrameMax);

/// <summary>How chunks group into regions, and how big a chunk is on the ground.</summary>
public readonly record struct UploadLayout(int ChunksX, int ChunksZ, int RegionSideChunks, float ChunkSideMetres);

/// <summary>What the camera sees, as flat data: the pivot and the box of ground in view.</summary>
public readonly record struct UploadFocus(WorldPoint Pivot, WorldPoint VisibleMin, WorldPoint VisibleMax);

/// <summary>
/// Chooses which dirty chunks go to the render each frame: at most so many regions and chunks, what is in view and
/// near the pivot first. A dirty chunk is never dropped (ADR-0017 D3).
/// </summary>
public sealed class UploadScheduler
{
    public UploadScheduler(UploadLimits limits, UploadLayout layout)
    {
    }

    public void MarkDirty(int chunkIndex) => throw new NotImplementedException();

    /// <returns>The chunks to upload this frame; valid until the next call.</returns>
    public ReadOnlySpan<int> NextBatch(in UploadFocus focus) => throw new NotImplementedException();
}
