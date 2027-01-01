using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// The roads as terraforming reads them (ADR-0016 D8): the live sections whose order takes a cell and, of those
/// without an order, the ones whose works have started and that lie on the ground, over their strip. Nothing here is
/// state: the strip comes from the axis and width the network keeps, and the levels from the orders of the road.
/// </summary>
public sealed class RoadFootprints(
    RoadNetwork network, IRoadWorkOrderReader orders, ITerrainReader terrain, IRoadRulesReader rules)
    : IRoadFootprintReader
{
    private static readonly Comparer<CellIndex> ByCell = Comparer<CellIndex>.Create(
        (left, right) => left.Value.CompareTo(right.Value));

    private static readonly Comparer<TargetCell> TargetByCell = Comparer<TargetCell>.Create(
        (left, right) => left.Cell.Value.CompareTo(right.Cell.Value));

    // The cells are asked for one by one, so the strips of the sections without an order are worked out once per
    // revision of the network. Only looked up by id, never walked.
    private readonly Dictionary<RoadSectionId, ImmutableArray<CellIndex>> _bareStrips = [];
    private long? _revision;

    public IReadOnlyList<RoadSegmentFootprint> At(CellIndex cell)
    {
        ForgetStripsOfAnOlderNetwork();

        return
        [
            .. LiveOrdered().Select(id => (Id: id, Taken: TakenBy(id)))
                .Where(section => Takes(section.Taken.Cells, cell))
                .Select(section => Describe(section.Id, section.Taken.Order)),
        ];
    }

    public bool IsRoad(CellIndex cell)
    {
        ForgetStripsOfAnOlderNetwork();

        return LiveOrdered().Any(id => Takes(TakenBy(id).Cells, cell));
    }

    /// <summary>The cells under the platforms of the junctions among some pieces of the roads. A platform reaches
    /// past the strips of its roads, and no order of theirs need keep it.</summary>
    internal static IEnumerable<CellIndex> JunctionCells(GridShape shape, RoadPieces pieces) => pieces.Pieces
        .Where(piece => piece.Kind == RoadPieceKind.Junction)
        .Select(piece => piece.Contour.Select(index => pieces.Vertices[index]).ToArray())
        .SelectMany(contour => RoadPlanSurface.CellsOf(
            GridResolve.ShapeCells(contour, shape.WidthCells, shape.HeightCells), shape))
        .Select(cell => cell.Index);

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

    // An order is looked for every time: its footprint may change without the network changing.
    private (ImmutableArray<CellIndex> Cells, RoadWorkOrderFootprint? Order) TakenBy(RoadSectionId id) =>
        FootprintOf(id) is { } order ? (order.Footprint, order) : (BareStripOf(id), null);

    private void ForgetStripsOfAnOlderNetwork()
    {
        if (_revision != network.Revision)
        {
            _bareStrips.Clear();
            _revision = network.Revision;
        }
    }

    private ImmutableArray<CellIndex> BareStripOf(RoadSectionId id)
    {
        if (!_bareStrips.TryGetValue(id, out var strip))
        {
            var section = network.Section(id);
            strip = LiesOnTheGround(section) ? StripOf(id, section.WidthMm) : [];
            _bareStrips.Add(id, strip);
        }

        return strip;
    }

    // [PREGUNTA: aplicada la recomendada — without an order only the strip is kept: the batters the order made are
    // ground by now]
    private bool LiesOnTheGround(RoadSection section) =>
        section.Condition.HasStarted && section.TypeId != rules.Footbridge?.TypeId;

    private RoadSegmentFootprint Describe(RoadSectionId id, RoadWorkOrderFootprint? order)
    {
        var section = network.Section(id);
        var strip = order is null ? BareStripOf(id) : StripOf(id, section.WidthMm);
        var beside = OrdersBeside(section.Road, id);
        return new RoadSegmentFootprint(
            id.Value,
            new RoadGroupId(section.Road.Value),
            StatusOf(section.Condition),
            order?.Footprint ?? strip,
            strip,
            [.. strip.Select(cell => new TargetCell(cell, PlannedLevel(order, beside, cell)))],
            [section.Start.Value, section.End.Value]);
    }

    // The orders of the other live sections of the road, from the lowest id: asked once for all the strip.
    private RoadWorkOrderFootprint[] OrdersBeside(RoadId road, RoadSectionId id) =>
    [
        .. network.SectionsOf(road).ToArray()
            .Where(other => other != id && network.HasLiveSection(other))
            .OrderBy(other => other.Value)
            .Select(FootprintOf)
            .OfType<RoadWorkOrderFootprint>(),
    ];

    private ImmutableArray<CellIndex> StripOf(RoadSectionId id, int widthMm) =>
        [.. RoadPlanSurface.StripCells(terrain.Shape, network.Axis(id), widthMm)];

    // What the order of the section gives the cell, if it has one; else what the first order beside it that plans
    // the cell gives; else the ground as it is.
    private Elevation PlannedLevel(RoadWorkOrderFootprint? own, RoadWorkOrderFootprint[] beside, CellIndex cell)
    {
        if (own is not null && TryLevelOf(own, cell, out var level))
        {
            return level;
        }

        foreach (var order in beside)
        {
            if (TryLevelOf(order, cell, out level))
            {
                return level;
            }
        }

        return terrain.Surface(cell);
    }
}
