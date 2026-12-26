using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// The roads as terraforming reads them (ADR-0016 D8): the live sections whose order takes a cell. Nothing here is
/// state: the strip comes from the axis and width the network keeps, and the levels from the order of the section.
/// </summary>
public sealed class RoadFootprints(
    RoadNetwork network, IRoadWorkOrderReader orders, ITerrainReader terrain, IRoadRulesReader rules)
    : IRoadFootprintReader
{
    private readonly IRoadRulesReader _rules = rules;

    private static readonly Comparer<CellIndex> ByCell = Comparer<CellIndex>.Create(
        (left, right) => left.Value.CompareTo(right.Value));

    private static readonly Comparer<TargetCell> TargetByCell = Comparer<TargetCell>.Create(
        (left, right) => left.Cell.Value.CompareTo(right.Cell.Value));

    public IReadOnlyList<RoadSegmentFootprint> At(CellIndex cell) =>
    [
        .. LiveOrdered().Select(id => (Id: id, Footprint: FootprintOf(id)))
            .Where(section => section.Footprint is not null && Takes(section.Footprint.Footprint, cell))
            .Select(section => Describe(section.Id, section.Footprint!)),
    ];

    private static bool Takes(ImmutableArray<CellIndex> cells, CellIndex cell) => cells.BinarySearch(cell, ByCell) >= 0;

    // [PREGUNTA: aplicada la recomendada — a blocked section keeps what it was, one that is cut is built, and one
    // being taken apart is under works on a road that was built]
    private static RoadSegmentStatus StatusOf(RoadSectionCondition condition) => condition.State switch
    {
        RoadSectionState.ConfirmedNotStarted => RoadSegmentStatus.NotStarted,
        RoadSectionState.UnderConstruction => RoadSegmentStatus.UnderConstruction,
        RoadSectionState.Blocked => condition.BlockedFrom == RoadSectionState.UnderConstruction
            ? RoadSegmentStatus.UnderConstruction
            : RoadSegmentStatus.NotStarted,
        RoadSectionState.Built or RoadSectionState.Cut => RoadSegmentStatus.Built,
        _ => RoadSegmentStatus.Replacing,
    };

    private static bool TryLevelOf(RoadWorkOrderFootprint order, CellIndex cell, out Elevation level)
    {
        var at = order.TargetLevels.BinarySearch(new TargetCell(cell, default), TargetByCell);
        level = at >= 0 ? order.TargetLevels[at].Target : default;
        return at >= 0;
    }

    private IEnumerable<RoadSectionId> LiveOrdered() =>
        network.SectionIds.Where(network.HasLiveSection).OrderBy(id => id.Value);

    private RoadWorkOrderFootprint? FootprintOf(RoadSectionId id) =>
        network.WorkOrderOf(id) is { } order && orders.TryGetFootprint(order, out var footprint) ? footprint : null;

    private RoadSegmentFootprint Describe(RoadSectionId id, RoadWorkOrderFootprint order)
    {
        var section = network.Section(id);
        var strip = StripOf(id, section.WidthMm);
        return new RoadSegmentFootprint(
            id.Value,
            new RoadGroupId(section.Road.Value),
            StatusOf(section.Condition),
            order.Footprint,
            strip,
            [.. strip.Select(cell => new TargetCell(cell, PlannedLevel(id, section.Road, order, cell)))],
            [section.Start.Value, section.End.Value]);
    }

    private ImmutableArray<CellIndex> StripOf(RoadSectionId id, int widthMm)
    {
        var axis = network.Axis(id);

        // Only the cells matter: the levels the strip is asked for are not used.
        return [.. RoadPlanSurface.Strip(terrain.Shape, new StripSource(axis, [axis], widthMm), (_, _) => 0)
            .Select(target => target.Cell)];
    }

    // What the order of the section gives the cell; else what the order of the lowest section of its road that
    // plans it gives; else the ground as it is.
    private Elevation PlannedLevel(RoadSectionId id, RoadId road, RoadWorkOrderFootprint own, CellIndex cell)
    {
        if (TryLevelOf(own, cell, out var level))
        {
            return level;
        }

        foreach (var other in network.SectionsOf(road).ToArray().Where(other => other != id).OrderBy(other => other.Value))
        {
            if (network.HasLiveSection(other) && FootprintOf(other) is { } order && TryLevelOf(order, cell, out level))
            {
                return level;
            }
        }

        return terrain.Surface(cell);
    }
}
