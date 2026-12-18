using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The group the orders of the segments of one road share: they do not overlap and they share their
/// earth (roads, rule 6). The default value is no road.</summary>
public readonly record struct RoadGroupId(long Value);

/// <summary>The cells of a node of the roads: those within half the widest road of it (roads, rule 6).
/// </summary>
public readonly record struct RoadNodeCells(long NodeId, ImmutableArray<CellIndex> Cells);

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
}

/// <summary>What the order of a road segment takes of the ground. The strip under the width of the road is not
/// here: the roads derive it from their network.</summary>
/// <param name="Footprint">All the cells of the order, batters included, ascending and without repeats.</param>
/// <param name="TargetLevels">The level of each cell its own cuts and fills change, by ascending cell.</param>
public sealed record RoadWorkOrderFootprint(
    ImmutableArray<CellIndex> Footprint, ImmutableArray<TargetCell> TargetLevels);

/// <summary>What whoever only reads may ask of the order of a road segment.</summary>
public interface IRoadWorkOrderReader
{
    /// <summary>How far the order is; false if there is no such order.</summary>
    bool TryGetState(WorkOrderId order, out WorkOrderState state);

    /// <summary>The footprint and the target levels of the order; false if there is no such order.</summary>
    bool TryGetFootprint(WorkOrderId order, [NotNullWhen(true)] out RoadWorkOrderFootprint? footprint);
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

    /// <summary>Whether the order can be given up: it exists, is not over and is not blocked.</summary>
    bool CanCancel(WorkOrderId order);

    /// <summary>Gives up the order as <c>terraforming.cancel</c> does; only if <see cref="CanCancel"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">The order cannot be cancelled.</exception>
    void Cancel(WorkOrderId order);
}

/// <summary>The port of <see cref="IRoadWorkOrders"/>.</summary>
public sealed class RoadWorkOrders(
    WorkOrderValidation validation, WorkOrders orders, CancelWorkOrderHandler cancellation) : IRoadWorkOrders
{
    // Commit groups are numbered by work order, so the groups of the roads take the upper half: a technical
    // value, never reached by either count.
    private const long RoadCommitGroups = 1L << 62;

    /// <summary>Whether the order can be built: the validation of any other order, told its group, and the
    /// slope of its platforms.</summary>
    /// <param name="group">The road.</param>
    /// <param name="surface">The level of each cell of the strip.</param>
    /// <param name="platforms">Those of the junctions the segment reaches, if any; they prevail over the
    /// strip.</param>
    /// <param name="nodes">The nodes the segment ends at.</param>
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
        ImmutableArray<RoadNodeCells> nodes = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(group.Value, nameof(group));
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(group.Value, RoadCommitGroups, nameof(group));
        var area = JunctionPlatform.Lay(surface, platforms, validation.Shape);
        var evaluation = validation.Evaluate(area, road: new RoadSite(group, nodes));

        // What is in the way comes before what the shape of the order lacks.
        var isTooSteep = !platforms.IsDefault && platforms.Any(platform => platform.IsTooSteep);
        return evaluation.IsBuildable && isTooSteep
            ? new WorkOrderEvaluation(WorkOrderRejections.SlopeTooSteep, evaluation.Footprint, [], [])
            : evaluation;
    }

    public WorkOrderId Create(
        RoadGroupId group,
        ImmutableArray<TargetCell> surface,
        ImmutableArray<JunctionPlatform> platforms = default,
        ImmutableArray<RoadNodeCells> nodes = default)
    {
        var evaluation = Evaluate(group, surface.AsSpan(), platforms, nodes);
        if (!evaluation.IsBuildable)
        {
            throw new InvalidOperationException(
                $"The order of road group {group.Value} cannot be built: reason {evaluation.Reason.Id}.");
        }

        // Without its footprint an order would block nothing.
        var order = orders.Create([.. evaluation.Segments], [.. evaluation.Footprint], group: group);
        orders.JoinNodes(order, nodes);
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

    internal static long CommitGroupOf(RoadGroupId group) => RoadCommitGroups | group.Value;
}
