using System;
using System.Collections.Generic;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>The field of the ditches, by tiles of one chunk.</summary>
public sealed class DitchField : IDugTileSource
{
    private readonly Dictionary<int, DugFieldTile> _tiles = [];

    public DitchField(DugFieldSettings settings, int chunkSideMm, int chunksX, int chunksZ)
    {
    }

    /// <returns>The chunks whose tile is another or is gone, ascending.</returns>
    public IReadOnlyList<int> Apply(StepPublication publication) => _tiles.Count < 0 ? [] : throw new NotImplementedException();

    /// <returns>As <see cref="Apply"/>, for the whole set of ditches there is now.</returns>
    public IReadOnlyList<int> Update(IReadOnlyList<PublishedDitch> ditches) => _tiles.Count < 0 ? [0] : [];

    public DugFieldTile? TileOf(int chunkIndex) => _tiles.GetValueOrDefault(chunkIndex);
}
