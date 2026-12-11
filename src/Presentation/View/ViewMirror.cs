using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>The replica the view keeps of the grid layers (ADR-0010 D4, shape C).</summary>
public sealed class ViewMirror
{
    public ViewMirror(params MirrorLayer[] layers)
    {
    }

    public void Apply(StepPublication publication) => throw new NotImplementedException();

    public long ChunkVersion(LayerId layer, int chunkIndex) => throw new NotImplementedException();
}
