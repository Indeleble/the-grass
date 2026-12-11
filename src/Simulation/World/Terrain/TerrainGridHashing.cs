using System;
using System.Collections.Generic;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.World.Terrain;

public sealed partial class TerrainGrid : IHashableState
{
    public string SystemId => "world.terrain";

    /// <summary>The substrate IDs the load integers of this run point into.</summary>
    public IReadOnlyList<string> SubstrateIds => _substrateIds;

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        TerrainStateWriter.Hashed(writer, LiveState());
    }

    private TerrainStateView LiveState() => new()
    {
        Shape = Shape,
        Surface = _surface,
        SubstrateIds = _substrateIds,
        Fills = _fillStrata.All,
        Rises = _obstacleRises.All,
        Channels = _channels.All,
    };
}
