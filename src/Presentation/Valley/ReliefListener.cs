using System;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Valley;

/// <summary>What is laid on the ground is laid again when a work moves it (story 088d3b2): only a chunk of relief calls
/// for it.</summary>
public sealed class ReliefListener(Action groundMoved)
{
    /// <summary>Takes a chunk the replica received; it matches <see cref="ViewMirror.ChunkApplied"/>.</summary>
    public void OnChunkApplied(LayerId layer, int chunkIndex)
    {
        if (layer == ValleyTerrainFeed.ReliefLayer)
        {
            groundMoved();
        }
    }
}
