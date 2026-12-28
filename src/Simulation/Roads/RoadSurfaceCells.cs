using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>Which cells the surface of a road takes from the ground.</summary>
public interface IRoadSurfaceReader
{
    /// <summary>All of them, in no particular order, for whoever goes over the whole map.</summary>
    IReadOnlyCollection<CellIndex> CoveredCells { get; }

    bool CoversGround(CellIndex cell);
}

/// <summary>Which sections are footbridges.</summary>
public interface IRoadDecks
{
    bool IsFootbridge(RoadSectionId id);
}

/// <summary>The footbridges of the network are the sections of the footbridge road type, so nothing is kept for
/// them.</summary>
public sealed class RoadDecksByType(RoadNetwork network, IRoadRulesReader rules) : IRoadDecks
{
    public bool IsFootbridge(RoadSectionId id) =>
        throw new NotImplementedException($"{network.Revision} {rules.Footbridge} {id}");
}

/// <summary>
/// The cells under the width of the sections whose works have started, but not under a footbridge: grass grows
/// below its deck. Read from the network, whatever order the section has, if any. The cells are worked out
/// again only when the network changes, as they are asked for one by one over the whole map.
/// </summary>
public sealed class RoadSurfaceCells(RoadNetwork network, GridShape shape, IRoadDecks? decks = null)
    : IRoadSurfaceReader
{
    private readonly HashSet<CellIndex> _covered = [];
    private long? _revision;

    public IReadOnlyCollection<CellIndex> CoveredCells
    {
        get
        {
            Refresh();

            return _covered;
        }
    }

    public bool CoversGround(CellIndex cell)
    {
        Refresh();

        return _covered.Contains(cell);
    }

    private void Refresh()
    {
        if (_revision != network.Revision)
        {
            Rebuild();
        }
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

            AddStripCells(network.Axis(id), section.WidthMm);
        }

        _revision = network.Revision;
    }

    // The cells of RoadPlanSurface.Strip without its levels, which would look along the whole axis for every
    // cell. CellsUnder will not do: it leaves out the cells only the axis crosses.
    private void AddStripCells(ReadOnlyMemory<Mm2> axis, int widthMm)
    {
        var runs = PathFootprint.Cells(
            [.. StrokeBand.Rectangles(axis, widthMm)], [axis.ToArray()], shape.WidthCells, shape.HeightCells);

        foreach (var (cell, _) in RoadPlanSurface.CellsOf(runs, shape))
        {
            _covered.Add(cell);
        }
    }

    private static bool IsLaid(RoadSectionCondition condition) =>
        condition.HasStarted && !RoadSectionTransitions.IsFinal(condition.State);
}
