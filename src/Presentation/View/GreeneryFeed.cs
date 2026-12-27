using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>The replica of the two layers of grass.</summary>
public readonly record struct GreeneryReplica(MirrorLayer<byte> Green, MirrorLayer<byte> Dry);

/// <summary>The queue of the green: the grass chunks the replica received, a capped batch per frame.</summary>
public sealed class GreeneryFeed
{
    // Only the signatures: nothing is queued yet.
    private int _uploaded;

    public GreeneryFeed(GreeneryReplica replica, UploadLimits limits, UploadLayout layout, IGreeneryTarget target)
    {
    }

    public void OnChunkApplied(LayerId layer, int chunkIndex) => _uploaded = 0;

    public int UploadFrame(in UploadFocus focus) => _uploaded;
}
