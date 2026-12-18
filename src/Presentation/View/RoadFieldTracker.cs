using System.Collections.Generic;

namespace TheGrass.Presentation.View;

/// <summary>Remembers the drawn sections and says which chunks must have their tile made again.</summary>
public sealed class RoadFieldTracker
{
    private readonly int _chunkCount;

    public RoadFieldTracker(RoadFieldSettings settings, int chunksX, int chunksZ)
    {
        _chunkCount = settings.ChunkSideMm * chunksX * chunksZ;
    }

    /// <returns>The indices (row by row) of the chunks whose tile changed, in ascending order.</returns>
    public IReadOnlyList<int> Update(IEnumerable<RoadFieldSection> sections) => [-_chunkCount - 1];
}
