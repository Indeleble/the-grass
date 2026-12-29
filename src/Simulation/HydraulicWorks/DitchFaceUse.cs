using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>
/// What holds each face for a new ditch, the same for the tool and for the command handler. A face is taken by a
/// canal of its own or by what is on either of its two cells: a dirt road, a building, an unfinished work order or
/// a wall. A footbridge leaves it free (hydraulic works, rules 3, 10 and 13).
/// </summary>
public sealed class DitchFaceUse : IFaceReader
{
    private readonly ITerrainReader _terrain;
    private readonly IRoadFootprintReader _roads;
    private readonly RoadNetwork _network;
    private readonly IRoadDecks _decks;
    private readonly IWorkOrderSites _works;
    private readonly FaceChannels _grid;

    // Internal because the orders are read through a port that is: the state passes its orders, a capture what it
    // has published.
    internal DitchFaceUse(
        ITerrainReader terrain, IRoadFootprintReader roads, RoadNetwork network, IRoadDecks decks,
        IWorkOrderSites works)
    {
        _terrain = terrain;
        _roads = roads;
        _network = network;
        _decks = decks;
        _works = works;
        _grid = new(terrain.Shape);
    }

    public FaceUse UseOf(FaceIndex face)
    {
        if (_terrain.TryGetChannel(face, out _))
        {
            return FaceUse.Channel;
        }

        return WhyOccupied(face) is null ? FaceUse.Free : FaceUse.Occupied;
    }

    /// <summary>The id of <see cref="DitchReasons"/> of what its two cells hold; null if nothing is in the way.
    /// </summary>
    public string? WhyOccupied(FaceIndex face)
    {
        var (owner, neighbour) = CellsOf(face);

        return WhyOccupied(owner) ?? WhyOccupied(neighbour);
    }

    /// <summary>The two cells of a face of the map, the lower index first.</summary>
    public (CellIndex Owner, CellIndex Neighbour) CellsOf(FaceIndex face) => _grid.CellsOf(face);

    private string? WhyOccupied(CellIndex cell)
    {
        if (HasDirtRoad(cell) || _terrain.Occupancy(cell).HasFlag(CellOccupancy.NoBuilding))
        {
            return DitchReasons.FaceOccupied;
        }

        // A canal locks both columns, so an order that still has to change one would never end.
        if (_works.IsOverlapped(cell, default))
        {
            return DitchReasons.FaceUnderWorks;
        }

        // Only walls raise a cell over its ground.
        return _terrain.Effective(cell).Units > _terrain.Surface(cell).Units ? DitchReasons.FaceInWall : null;
    }

    private bool HasDirtRoad(CellIndex cell) =>
        _roads.At(cell).Any(segment => !_decks.IsFootbridge(new(segment.SegmentId))) || IsPlannedUnder(cell);

    // A flat road asks for no order, so its footprint does not show it until its works begin, at the end of the
    // step it was confirmed in: a ditch sent in that same step must find it too.
    private bool IsPlannedUnder(CellIndex cell)
    {
        foreach (var id in _network.SectionIds)
        {
            if (IsPlannedWithoutAnOrder(id)
                && RoadPlanSurface.StripCells(_terrain.Shape, _network.Axis(id), _network.Section(id).WidthMm)
                    .Contains(cell))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsPlannedWithoutAnOrder(RoadSectionId id) =>
        _network.HasLiveSection(id)
        && !_network.Section(id).Condition.HasStarted
        && _network.WorkOrderOf(id) is null
        && !_decks.IsFootbridge(id);
}
