using System.Collections.Generic;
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
/// below its deck. Read from the network, whatever order the section has, if any. The cells are worked out
/// again only when the network changes, as they are asked for one by one over the whole map.
/// </summary>
public sealed class RoadSurfaceCells(RoadNetwork network, GridShape shape, IRoadDecks? decks = null)
    : IRoadSurfaceReader
{
    // Only asked whether it holds a cell, so its order never shows.
    private readonly HashSet<CellIndex> _covered = [];
    private long? _revision;

    public bool CoversGround(CellIndex cell)
    {
        if (_revision != network.Revision)
        {
            Rebuild();
        }

        return _covered.Contains(cell);
    }

    private void Rebuild()
    {
        _covered.Clear();
        foreach (var id in network.SectionIds)
        {
            var section = network.Section(id);
            if (!IsLaid(section.Condition) || decks?.IsFootbridge(id) == true)
            {
                continue;
            }

            var axis = network.Axis(id);

            // Only the cells matter: the levels the strip is asked for are not used.
            foreach (var target in RoadPlanSurface.Strip(shape, new(axis, [axis], section.WidthMm), (_, _) => 0))
            {
                _covered.Add(target.Cell);
            }
        }

        _revision = network.Revision;
    }

    private static bool IsLaid(RoadSectionCondition condition) =>
        condition.HasStarted && !RoadSectionTransitions.IsFinal(condition.State);
}
