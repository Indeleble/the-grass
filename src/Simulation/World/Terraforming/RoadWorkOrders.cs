using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The group the orders of the segments of one road share: they do not overlap and they share their
/// earth (roads, rule 6). The default value is no road.</summary>
public readonly record struct RoadGroupId(long Value);

/// <summary>The cells of a node of the roads: those within half the widest road of it (roads, rule 6), those of the
/// platform laid there, if any, and those where the strip of a road that ends there meets another road's.</summary>
/// <param name="CutGroup">For a node that splits a road whose works have not begun, that road: its orders go with those
/// of the node in its cells, although they were confirmed without it. The default value for any other node.</param>
public readonly record struct RoadNodeCells(
    long NodeId, ImmutableArray<CellIndex> Cells, RoadGroupId CutGroup = default)
{
    /// <summary>Whether the order only lies there beside those of the node and makes all its own works, as the roads at
    /// the two ends of a footbridge do: a cell both change ends at the higher of their fills or the lower of their cuts,
    /// whichever comes first. It is not recorded with the order.</summary>
    public bool IsOnlyBeside { get; init; }
}

/// <summary>What terraforming needs to know of how far a road segment is. A blocked one keeps what it
/// was.</summary>
public enum RoadSegmentStatus : byte
{
    NotStarted,
    UnderConstruction,
    Built,
    Replacing,
}

/// <summary>A road segment as terraforming sees it.</summary>
/// <param name="Footprint">The cells its earthworks and surface take.</param>
/// <param name="Strip">The cells under its width, which nobody else may change.</param>
/// <param name="PlannedGrade">The level each cell of the strip will end at.</param>
/// <param name="Nodes">The nodes it ends at.</param>
public sealed record RoadSegmentFootprint(
    long SegmentId,
    RoadGroupId Group,
    RoadSegmentStatus Status,
    ImmutableArray<CellIndex> Footprint,
    ImmutableArray<CellIndex> Strip,
    ImmutableArray<TargetCell> PlannedGrade,
    ImmutableArray<long> Nodes);

/// <summary>Read-only view of the roads; terraforming never writes them (ADR-0016, D8).</summary>
public interface IRoadFootprintReader
{
    /// <summary>The segments whose footprint holds the cell, by ascending id.</summary>
    IReadOnlyList<RoadSegmentFootprint> At(CellIndex cell);

    /// <summary>Whether <see cref="At"/> gives any segment, for whoever asks no more than that.</summary>
    bool IsRoad(CellIndex cell) => At(cell).Count > 0;
}

/// <summary>What the order of a road segment takes of the ground. The strip under the width of the road is not
/// here: the roads derive it from their network.</summary>
/// <param name="Footprint">All the cells of the order, batters included, ascending and without repeats.</param>
/// <param name="TargetLevels">The level of each cell its own cuts and fills change, by ascending cell.</param>
public sealed record RoadWorkOrderFootprint(
    ImmutableArray<CellIndex> Footprint, ImmutableArray<TargetCell> TargetLevels);

/// <summary>What a road asks of the order of one of its segments.</summary>
/// <param name="Surface">The level of each cell of the strip and, for a part of a segment that is split, of the
/// platforms its order already had.</param>
/// <param name="Platforms">Those of the junctions the segment reaches; they prevail over the surface.</param>
/// <param name="Nodes">The nodes whose cells the order shares: those the segment ends at, those of the network or added
/// by other cuts under its platforms, and those its previous order had and it still takes cells of.</param>
/// <param name="GivenUp">The orders cancelled for this one: it makes the banks they had taken off the others.</param>
public sealed record RoadOrderRequest(
    RoadGroupId Group,
    ImmutableArray<TargetCell> Surface,
    ImmutableArray<JunctionPlatform> Platforms,
    ImmutableArray<RoadNodeCells> Nodes,
    ImmutableArray<WorkOrderId> GivenUp = default);

/// <summary>What whoever only reads may ask of the order of a road segment.</summary>
public interface IRoadWorkOrderReader
{
    /// <summary>How far the order is; false if there is no such order.</summary>
    bool TryGetState(WorkOrderId order, out WorkOrderState state);

    /// <summary>The footprint and the target levels of the order; false if there is no such order.</summary>
    bool TryGetFootprint(WorkOrderId order, [NotNullWhen(true)] out RoadWorkOrderFootprint? footprint);

    /// <summary>What an order that has not begun was asked for, to ask it again of the parts of its segment: its
    /// levels without its banks, which whoever takes them on makes again.</summary>
    /// <param name="strip">The cells under the width of the segment.</param>
    RoadOrderRequest AskedOf(WorkOrderId order, IReadOnlyCollection<CellIndex> strip);

    /// <summary>Why the requests cannot be confirmed one after another once the orders they replace are given up;
    /// <see cref="ReasonCode.None"/> if they can.</summary>
    ReasonCode RejectionToReplace(IReadOnlyList<RoadOrderRequest> requests);

    /// <summary>Whether <see cref="RejectionToReplace"/> finds nothing.</summary>
    bool CanReplace(IReadOnlyList<RoadOrderRequest> requests) => RejectionToReplace(requests) == ReasonCode.None;

    /// <summary>The earthworks as they are for whoever replaces those orders: the ones not begun count as given up. One
    /// that has begun is in the way, for its closing is not yet absorbed by the new works (roads, rule 11; story 118).
    /// </summary>
    IRoadEarthworksReader InPlaceOf(ImmutableArray<WorkOrderId> replaced);

    /// <summary>Whether what is asked now of the segment of an order makes some of the cells the order had left to the
    /// others given up with it.</summary>
    bool TakesBackBanks(WorkOrderId order, RoadOrderRequest request) => false;
}

/// <summary>How a road asks for the order of one of its segments, or gives it up, inside its own command, so
/// that both happen or neither does.</summary>
public interface IRoadWorkOrders : IRoadWorkOrderReader, IRoadEarthworksReader, IOwnerWriteAccess
{
    /// <summary>Confirms the order; only after <see cref="IRoadEarthworksReader.Evaluate"/> accepts it.
    /// </summary>
    /// <exception cref="InvalidOperationException">The order cannot be built.</exception>
    WorkOrderId Create(
        RoadGroupId group,
        ImmutableArray<TargetCell> surface,
        ImmutableArray<JunctionPlatform> platforms = default,
        ImmutableArray<RoadNodeCells> nodes = default);

    IRoadEarthworksReader IRoadWorkOrderReader.InPlaceOf(ImmutableArray<WorkOrderId> replaced) => this;

    /// <summary>Confirms what a request asks for; null if it leaves the ground as it is, which needs no order.</summary>
    /// <exception cref="InvalidOperationException">The order cannot be built.</exception>
    WorkOrderId? Order(RoadOrderRequest request)
    {
        var evaluation = Evaluate(request.Group, request.Surface.AsSpan(), request.Platforms, request.Nodes);

        return evaluation.IsBuildable && evaluation.Segments.Count == 0
            ? null
            : Create(request.Group, request.Surface, request.Platforms, request.Nodes);
    }

    /// <summary>Whether the order can be given up: it exists, is not over and is not blocked.</summary>
    bool CanCancel(WorkOrderId order);

    /// <summary>Gives up the order as <c>terraforming.cancel</c> does; only if <see cref="CanCancel"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">The order cannot be cancelled.</exception>
    void Cancel(WorkOrderId order);
}

/// <summary>What an order lays where it is only beside another one (<see cref="RoadNodeCells.IsOnlyBeside"/>).</summary>
internal static class WorksBeside
{
    /// <summary>The site with only the nodes where its order shares works with others.</summary>
    public static RoadSite SharingWorks(RoadSite site) =>
        site.Nodes.IsDefault ? site : site with { Nodes = [.. site.Nodes.Where(node => !node.IsOnlyBeside)] };

    /// <summary>What all the cells of the order take less what those that no other one may have done take.</summary>
    public static Duration Of(WorkOrderValidation validation, in RoadSite site, WorkOrderEvaluation order)
    {
        var beside = (site.Nodes.IsDefault ? [] : site.Nodes)
            .Where(node => node.IsOnlyBeside)
            .SelectMany(node => node.Cells)
            .ToHashSet();
        if (beside.Count == 0)
        {
            return default;
        }

        PlannedCell[] own =
        [
            .. order.Segments.Where(segment => segment.Task is SegmentTask.Cut or SegmentTask.Fill)
                .SelectMany(segment => segment.Cells)
                .Select(cell => new PlannedCell(cell.Cell, validation.Terrain.Surface(cell.Cell), cell.Target)),
        ];

        return new(WorkOf(validation, own) - WorkOf(validation, [.. own.Where(cell => !beside.Contains(cell.Cell))]));
    }

    private static long WorkOf(WorkOrderValidation validation, PlannedCell[] cells) =>
        SegmentPlan.Of(validation.Shape, validation.Parameters, cells).Segments
            .Sum(segment => validation.Definition(segment, stockpilesToPrepare: 0).Work.Milliseconds);
}

/// <summary>The port of <see cref="IRoadWorkOrders"/>.</summary>
public sealed class RoadWorkOrders(
    WorkOrderValidation validation, WorkOrders orders, CancelWorkOrderHandler cancellation) : IRoadWorkOrders
{
    // Commit groups are numbered by work order, so the groups of the roads take the upper half: a technical
    // value, never reached by either count.
    private const long RoadCommitGroups = 1L << 62;

    /// <summary>The group of a road not confirmed yet: the last one there is, which no road reaches.</summary>
    internal static readonly RoadGroupId PlannedGroup = new(RoadCommitGroups - 1);

    private WorkOrderValidation Validation => validation;

    /// <summary>Whether the order can be built: the validation of any other order, told its group, and the
    /// slope of its platforms.</summary>
    /// <param name="group">The road.</param>
    /// <param name="surface">The level of each cell of the strip.</param>
    /// <param name="platforms">Those of the junctions the segment reaches, if any; they prevail over the
    /// strip.</param>
    /// <param name="nodes">Those the segment ends at and those under its platforms.</param>
    public WorkOrderEvaluation Evaluate(
        RoadGroupId group,
        ReadOnlySpan<TargetCell> surface,
        ImmutableArray<JunctionPlatform> platforms = default,
        ImmutableArray<RoadNodeCells> nodes = default) =>
        EvaluateWith(validation, group, surface, platforms, nodes);

    /// <summary>The same evaluation over any validation: the state's and a capture's give one answer
    /// (ADR-0016, D8).</summary>
    internal static WorkOrderEvaluation EvaluateWith(
        WorkOrderValidation validation,
        RoadGroupId group,
        ReadOnlySpan<TargetCell> surface,
        ImmutableArray<JunctionPlatform> platforms = default,
        ImmutableArray<RoadNodeCells> nodes = default) =>
        EvaluateAt(validation, new RoadSite(group, nodes), surface, platforms);

    private static WorkOrderEvaluation EvaluateAt(
        WorkOrderValidation validation,
        in RoadSite site,
        ReadOnlySpan<TargetCell> surface,
        ImmutableArray<JunctionPlatform> platforms) => EvaluateAt(validation, site, surface, platforms, out _);

    /// <param name="joined">The site with the banks of what it lays at its nodes.</param>
    private static WorkOrderEvaluation EvaluateAt(
        WorkOrderValidation validation,
        in RoadSite site,
        ReadOnlySpan<TargetCell> surface,
        ImmutableArray<JunctionPlatform> platforms,
        out RoadSite joined)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(site.Group.Value, nameof(site));
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(site.Group.Value, RoadCommitGroups, nameof(site));
        var area = JunctionPlatform.Lay(surface, platforms, validation.Shape);
        joined = WithBanks(validation, site, area);
        var evaluation = validation.Evaluate(area, road: joined);

        // What is in the way comes before what the shape of the order lacks.
        var isTooSteep = !platforms.IsDefault && platforms.Any(platform => platform.IsTooSteep);
        return evaluation.IsBuildable && isTooSteep
            ? new WorkOrderEvaluation(WorkOrderRejections.SlopeTooSteep, evaluation.Footprint, [], [])
            : evaluation with { WorkBeside = WorksBeside.Of(validation, site, evaluation) };
    }

    // Every road at a node lays its platform, and with it the same banks: they are of the node as the platform is, and the
    // first order makes them. They are not recorded with the order, whose nodes tell what it was asked for (AskedOf).
    private static RoadSite WithBanks(WorkOrderValidation validation, in RoadSite site, TargetCell[] area)
    {
        if (site.Nodes.IsDefaultOrEmpty || Array.Exists(area, target => target.Cell.Value >= validation.Shape.CellCount))
        {
            return site;
        }

        return site with { Nodes = [.. site.Nodes.Select(node => WithBanks(validation, node, area))] };
    }

    private static RoadNodeCells WithBanks(WorkOrderValidation validation, RoadNodeCells node, TargetCell[] area)
    {
        // What it makes there is its own, banks too.
        if (node.IsOnlyBeside)
        {
            return node;
        }

        var cells = node.Cells.ToHashSet();
        TargetCell[] laid = [.. area.Where(target => cells.Contains(target.Cell))];

        return node with
        {
            Cells = [.. node.Cells.Union(validation.CellsWithBanks(laid)).OrderBy(cell => cell.Value)],
        };
    }

    public WorkOrderId Create(
        RoadGroupId group,
        ImmutableArray<TargetCell> surface,
        ImmutableArray<JunctionPlatform> platforms = default,
        ImmutableArray<RoadNodeCells> nodes = default) =>
        Create(group, nodes, Evaluate(group, surface.AsSpan(), platforms, nodes));

    public IRoadEarthworksReader InPlaceOf(ImmutableArray<WorkOrderId> replaced) => new Replacement(this, replaced);

    public WorkOrderId? Order(RoadOrderRequest request)
    {
        var evaluation = EvaluateAt(validation, SiteOf(request), request.Surface.AsSpan(), request.Platforms);

        return evaluation.IsBuildable && evaluation.Segments.Count == 0
            ? null
            : Create(request.Group, request.Nodes, evaluation);
    }

    private bool IsIn(WorkOrderId order, WorkOrderState state) => TryGetState(order, out var at) && at == state;

    private static RoadSite SiteOf(RoadOrderRequest request) => new(request.Group, request.Nodes, request.GivenUp);

    private WorkOrderId Create(RoadGroupId group, ImmutableArray<RoadNodeCells> nodes, WorkOrderEvaluation evaluation)
    {
        if (!evaluation.IsBuildable)
        {
            throw new InvalidOperationException(
                $"The order of road group {group.Value} cannot be built: reason {evaluation.Reason.Id}.");
        }

        // Without its footprint an order would block nothing.
        var order = orders.Create([.. evaluation.Segments], [.. evaluation.Footprint], group: group);
        orders.JoinNodes(order, WorksBeside.SharingWorks(new(group, nodes)).Nodes);
        return order;
    }

    public bool TryGetState(WorkOrderId order, out WorkOrderState state) => orders.TryGetState(order, out state);

    public bool TryGetFootprint(WorkOrderId order, [NotNullWhen(true)] out RoadWorkOrderFootprint? footprint) =>
        orders.TryGetRoadFootprint(order, out footprint);

    public bool CanCancel(WorkOrderId order) => cancellation.CanCancel(order);

    public void Cancel(WorkOrderId order)
    {
        if (!CanCancel(order))
        {
            throw new InvalidOperationException($"Work order {order.Value} cannot be cancelled.");
        }

        cancellation.Cancel(order);
    }

    public bool TakesBackBanks(WorkOrderId order, RoadOrderRequest request)
    {
        if (!orders.TryGetRoadFootprint(order, out var own))
        {
            return false;
        }

        var left = request.GivenUp.Where(other => other != order)
            .SelectMany(other => LevelsOf(other))
            .Select(target => target.Cell)
            .ToHashSet();
        left.IntersectWith(own.Footprint);
        left.ExceptWith(own.TargetLevels.Select(target => target.Cell));

        // Some of them may need no works, or be of another road by now.
        return left.Count > 0
            && EvaluateAt(validation, SiteOf(request), request.Surface.AsSpan(), request.Platforms) is { IsBuildable: true } now
            && now.Segments.Any(segment => segment.Cells.Any(cell => left.Contains(cell.Cell)));
    }

    private ImmutableArray<TargetCell> LevelsOf(WorkOrderId order) =>
        TryGetFootprint(order, out var footprint) ? footprint.TargetLevels : [];

    public RoadOrderRequest AskedOf(WorkOrderId order, IReadOnlyCollection<CellIndex> strip)
    {
        if (!orders.TryGetRoadFootprint(order, out var footprint))
        {
            throw new InvalidOperationException($"There is no work order {order.Value}.");
        }

        var site = new RoadSite(orders.RoadGroupOf(order), orders.NodesOf(order), [order]);
        var held = footprint.Footprint.ToHashSet();
        var levels = footprint.TargetLevels.ToDictionary(target => target.Cell, target => target.Target);

        // A cell of the strip without a level stays as the ground is, unless another order of the road takes it.
        TargetCell[] onTheStrip =
        [
            .. strip.Where(cell => held.Contains(cell)
                    && (levels.ContainsKey(cell) || !orders.IsOfEarlierSegment(cell, site)))
                .Select(cell => new TargetCell(cell, levels.GetValueOrDefault(cell, validation.Terrain.Surface(cell)))),
        ];
        var platforms = LevelsBeyond(onTheStrip, levels, site.Nodes);

        return new(
            site.Group, [.. onTheStrip.Concat(platforms).OrderBy(target => target.Cell.Value)], [], site.Nodes);
    }

    // The levels off the strip that are not banks: those of the platforms the segment already reached, which are in the
    // cells of their nodes. The banks of the strip may be there too; those of a platform start past its cells.
    private IEnumerable<TargetCell> LevelsBeyond(
        TargetCell[] strip, Dictionary<CellIndex, Elevation> levels, ImmutableArray<RoadNodeCells> nodes)
    {
        var atNodes = nodes.SelectMany(node => node.Cells).ToHashSet();
        var walls = new StandingWalls(validation.Shape, StandingWalls.Finished(orders));
        var laid = TargetSurface.Of(
                validation.Terrain, validation.Substrates, validation.Parameters.MaxBatterWidthM, strip, walls)
            .Cells.Select(planned => new TargetCell(planned.Cell, planned.Target))
            .ToHashSet();
        var drawn = strip.Select(target => target.Cell).ToHashSet();

        return levels.Select(level => new TargetCell(level.Key, level.Value)).Where(level =>
            atNodes.Contains(level.Cell) && !drawn.Contains(level.Cell) && !laid.Contains(level));
    }

    public ReasonCode RejectionToReplace(IReadOnlyList<RoadOrderRequest> requests)
    {
        // The other orders are only in the way by their cells, so what each request takes is all the later ones need.
        var taken = new List<(WorkOrders.RoadTie Road, HashSet<CellIndex> Cells)>();
        foreach (var request in requests)
        {
            var evaluation = EvaluateAt(
                validation, SiteOf(request), request.Surface.AsSpan(), request.Platforms, out var site);
            if (!evaluation.IsBuildable)
            {
                return evaluation.Reason;
            }

            if (taken.Exists(earlier => evaluation.Footprint.Any(
                cell => earlier.Cells.Contains(cell) && !earlier.Road.GoesWith(cell, site))))
            {
                return WorkOrderRejections.OverlapsWorkOrder;
            }

            taken.Add((
                new(request.Group.Value, WorkOrders.RoadTie.CellsOf(request.Nodes)), [.. evaluation.Footprint]));
        }

        return ReasonCode.None;
    }

    internal static long CommitGroupOf(RoadGroupId group) => RoadCommitGroups | group.Value;

    private sealed class Replacement(RoadWorkOrders port, ImmutableArray<WorkOrderId> replaced) : IRoadEarthworksReader
    {
        private readonly ImmutableArray<WorkOrderId> _givenUp =
            [.. replaced.Where(order => port.IsIn(order, WorkOrderState.ConfirmedNotStarted))];

        // Those of the road of the site would go with it.
        private readonly HashSet<CellIndex> _begun =
        [
            .. replaced.Where(order => port.IsIn(order, WorkOrderState.Started)).SelectMany(order =>
                port.TryGetFootprint(order, out var footprint) ? footprint.Footprint : []),
        ];

        public WorkOrderEvaluation Evaluate(
            RoadGroupId group,
            ReadOnlySpan<TargetCell> surface,
            ImmutableArray<JunctionPlatform> platforms = default,
            ImmutableArray<RoadNodeCells> nodes = default)
        {
            var evaluation = EvaluateAt(port.Validation, new(group, nodes, _givenUp), surface, platforms);

            return evaluation.IsBuildable && evaluation.Footprint.Any(_begun.Contains)
                ? new WorkOrderEvaluation(WorkOrderRejections.OverlapsWorkOrder, evaluation.Footprint, [], [])
                : evaluation;
        }
    }
}
