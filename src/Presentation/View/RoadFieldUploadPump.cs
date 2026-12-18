using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.View;

/// <summary>
/// Takes the road tiles that <see cref="RoadFieldTracker"/> marked to the drawn terrain, a capped batch per frame
/// (ADR-0017 D3). A tile is made at upload time from the sections of that frame, so one that waited goes up newest.
/// </summary>
public sealed class RoadFieldUploadPump
{
    public RoadFieldUploadPump(RoadFieldSettings settings, int chunksX, int chunksZ, int tilesPerFrameMax) =>
        throw new NotImplementedException();

    /// <summary>Queues the chunks the tracker marked; one that already waits keeps its place.</summary>
    public void Mark(IReadOnlyList<int> chunks) => throw new NotImplementedException();

    /// <summary>Uploads the batch of one frame and commits it once; nothing is committed without tiles.</summary>
    /// <returns>How many tiles were written or removed.</returns>
    public int UploadFrame(IReadOnlyList<RoadFieldSection> sections, IRoadFieldTarget target) =>
        throw new NotImplementedException();
}
