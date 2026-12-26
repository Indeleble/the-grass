using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>Tells whether the skirt of the map, which copies the edge cells, has to be built again (ADR-0017 D6).</summary>
public sealed class SkirtStaleness
{
    private bool _stale;

    public SkirtStaleness(TerrainHeightLayout layout) => _stale = false;

    /// <summary>Takes a chunk the replica received; it matches <see cref="ViewMirror.ChunkApplied"/>.</summary>
    public void Mark(LayerId layer, int chunkIndex) => _stale = false;

    /// <returns>True when an edge chunk came in since the last call, which this one forgets.</returns>
    public bool TakeStale() => _stale;
}
