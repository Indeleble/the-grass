using System;
using System.Collections.Generic;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.World.Terrain;

public sealed partial class TerrainGrid : IHashableState
{
    public string SystemId => "world.terrain";

    /// <summary>The substrate IDs the load integers of this run point into.</summary>
    public IReadOnlyList<string> SubstrateIds => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();
}
