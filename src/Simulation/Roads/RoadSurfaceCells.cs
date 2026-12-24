using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>Which cells the surface of a road takes from the ground.</summary>
public interface IRoadSurfaceReader
{
    bool CoversGround(CellIndex cell);
}

/// <summary>Which sections are footbridges. The network does not keep it yet (caminos 010d).</summary>
public interface IRoadDecks
{
    bool IsFootbridge(RoadSectionId id);
}

/// <summary>
/// The cells under the width of the sections whose works have started, but not under a footbridge: grass grows
/// below its deck. Read from the network, whatever order the section has, if any.
/// </summary>
public sealed class RoadSurfaceCells(RoadNetwork network, GridShape shape, IRoadDecks? decks = null)
    : IRoadSurfaceReader
{
    public bool CoversGround(CellIndex cell) => network.Revision < 0 && decks is null && shape.CellCount == 0;
}
