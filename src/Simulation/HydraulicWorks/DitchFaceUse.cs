using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>
/// What holds each face for a new ditch, the same for the tool and for the command handler. A face is taken by a
/// canal of its own or by what is on either of its two cells: a dirt road, a building, a stockpile, an unfinished
/// work order or a wall. A footbridge leaves it free (hydraulic works, rules 3, 10 and 13).
/// </summary>
public sealed class DitchFaceUse : IFaceReader
{
    private readonly ITerrainReader _terrain;
    private readonly Func<CellIndex, bool> _hasDirtRoad;
    private readonly IWorkOrderSites _works;
    private readonly Func<CellIndex, bool> _hasStockpile;
    private readonly FaceChannels _grid;

    // Internal because the orders are read through a port that is: the state passes its orders, a capture what it
    // has published.
    internal DitchFaceUse(
        ITerrainReader terrain, IRoadFootprintReader roads, RoadNetwork network, IRoadDecks decks,
        IWorkOrderSites works, Func<CellIndex, bool> hasStockpile)
        : this(terrain, new StateDirtRoads(terrain, roads, network, decks).Has, works, hasStockpile)
    {
    }

    /// <param name="hasDirtRoad">Whether a dirt road, built or confirmed, takes a cell.</param>
    /// <param name="hasStockpile">Whether a cell is of a stockpile, empty or not.</param>
    internal DitchFaceUse(
        ITerrainReader terrain, Func<CellIndex, bool> hasDirtRoad, IWorkOrderSites works,
        Func<CellIndex, bool> hasStockpile)
    {
        _terrain = terrain;
        _hasDirtRoad = hasDirtRoad;
        _works = works;
        _hasStockpile = hasStockpile;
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
        if (_hasDirtRoad(cell) || _terrain.Occupancy(cell).HasFlag(CellOccupancy.NoBuilding))
        {
            return DitchReasons.FaceOccupied;
        }

        // Said apart: it may be one the works made by themselves, which the player has not placed.
        if (_hasStockpile(cell))
        {
            return DitchReasons.FaceInStockpile;
        }

        // A canal locks both columns, so an order that still has to change one would never end.
        if (_works.IsOverlapped(cell, default))
        {
            return DitchReasons.FaceUnderWorks;
        }

        // Only walls raise a cell over its ground.
        return _terrain.Effective(cell).Units > _terrain.Surface(cell).Units ? DitchReasons.FaceInWall : null;
    }

    // The roads of the state: the footprints of the sections, the platforms of their junctions and, for a flat one
    // not begun, its strip.
    private sealed class StateDirtRoads(
        ITerrainReader terrain, IRoadFootprintReader roads, RoadNetwork network, IRoadDecks decks)
    {
        // The platforms are kept for one revision of the network. Only looked up, never walked.
        private HashSet<CellIndex> _platforms = [];
        private long? _revision;

        public bool Has(CellIndex cell) =>
            roads.At(cell).Any(segment => !decks.IsFootbridge(new(segment.SegmentId)))
            || IsPlannedUnder(cell)
            || IsOnAPlatform(cell);

        private bool IsOnAPlatform(CellIndex cell)
        {
            if (_revision != network.Revision)
            {
                _platforms = network.HasPieces
                    ? [.. RoadFootprints.JunctionCells(terrain.Shape, network.Pieces())]
                    : [];
                _revision = network.Revision;
            }

            return _platforms.Contains(cell);
        }

        // A flat road asks for no order, so its footprint does not show it until its works begin, at the end of the
        // step it was confirmed in: a ditch sent in that same step must find it too.
        private bool IsPlannedUnder(CellIndex cell)
        {
            foreach (var id in network.SectionIds)
            {
                if (IsPlannedWithoutAnOrder(id)
                    && RoadPlanSurface.StripCells(terrain.Shape, network.Axis(id), network.Section(id).WidthMm)
                        .Contains(cell))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsPlannedWithoutAnOrder(RoadSectionId id) =>
            network.HasLiveSection(id)
            && !network.Section(id).Condition.HasStarted
            && network.WorkOrderOf(id) is null
            && !decks.IsFootbridge(id);
    }
}
