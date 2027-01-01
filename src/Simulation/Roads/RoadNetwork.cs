using System;
using System.Collections.Generic;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// The confirmed network as state: roads, nodes and sections in entity tables (ADR-0006), with the chunk
/// index of the sections that are not in a final state (ADR-0016 D10). It does not validate drawings.
/// </summary>
public sealed partial class RoadNetwork
{
    private const string Owner = "roads";

    private readonly EntityTable<RoadId> _roads = new();
    private readonly EntityTable<RoadNodeId> _nodes = new();
    private readonly Column<NodeData> _nodeData;
    private readonly EntityTable<RoadSectionId> _sections = new();
    private readonly OwnerIndex<RoadSectionId, RoadId> _sectionRoads;
    private readonly Column<RoadSectionDraft> _sectionData;
    private readonly Column<RoadSectionCondition> _conditions;
    // Derived from the stroke: kept so that reading an axis does not sample it again.
    private readonly Column<ReadOnlyMemory<Mm2>> _axes;
    // Identifiers start at 1, so the default value stands for no order.
    private readonly Column<WorkOrderId> _workOrders;
    // The same for no replacement: only a section being replaced names one.
    private readonly Column<RoadSectionId> _replacements;
    // Empty but for footbridges.
    private readonly Column<ReadOnlyMemory<FootbridgePier>> _piers;
    // Replaced whole when a saved network is loaded.
    private NetworkChunkIndex _chunks;
    private readonly int _chunksX;
    private readonly int _chunksZ;
    private readonly int _chunkSideMm;
    private readonly long _mapWidthMm;
    private readonly long _mapDepthMm;

    public RoadNetwork(int chunksX, int chunksZ, int chunkSideMm)
    {
        _chunks = new(chunksX, chunksZ, chunkSideMm);
        (_chunksX, _chunksZ, _chunkSideMm) = (chunksX, chunksZ, chunkSideMm);
        _mapWidthMm = (long)chunksX * chunkSideMm;
        _mapDepthMm = (long)chunksZ * chunkSideMm;
        _nodeData = _nodes.AddColumn<NodeData>(Owner);
        _sectionRoads = _sections.AddOwnerIndex<RoadId>(Owner);
        _sectionData = _sections.AddColumn<RoadSectionDraft>(Owner);
        _conditions = _sections.AddColumn<RoadSectionCondition>(Owner);
        _axes = _sections.AddColumn<ReadOnlyMemory<Mm2>>(Owner);
        _workOrders = _sections.AddColumn<WorkOrderId>(Owner);
        _replacements = _sections.AddColumn<RoadSectionId>(Owner);
        _piers = _sections.AddColumn<ReadOnlyMemory<FootbridgePier>>(Owner);
    }

    /// <summary>Every section, final ones included, in ascending id order.</summary>
    public IReadOnlyList<RoadSectionId> SectionIds => _sections.Ids.ToArray();

    /// <summary>Every node, in ascending id order.</summary>
    internal ReadOnlySpan<RoadNodeId> NodeIds => _nodes.Ids;

    /// <summary>
    /// Grows with every change of a node, of a section, of its condition or of its order, so that the publisher knows
    /// when to build again. It is not state: it is neither hashed nor saved.
    /// </summary>
    internal long Revision { get; private set; }

    internal int ChunksX => _chunksX;

    internal int ChunksZ => _chunksZ;

    internal int ChunkSideMm => _chunkSideMm;

    public RoadId AddRoad() => _roads.Add();

    public RoadNodeId AddNode(Mm2 position, int heightTenthMm)
    {
        ThrowIfOutsideTheMap(position);
        var id = _nodes.Add();
        _nodeData[_nodes.Count - 1] = new(position, heightTenthMm);
        Revision++;

        return id;
    }

    /// <exception cref="ArgumentException">The stroke does not join its nodes or leaves the map.</exception>
    public RoadSectionId AddSection(in RoadSectionDraft draft) =>
        Insert(draft, AxisOf(draft), new(RoadSectionState.ConfirmedNotStarted, false, false));

    public RoadNode Node(RoadNodeId id)
    {
        var data = _nodeData[RowOf(_nodes, id)];

        return new(id, data.Position, data.HeightTenthMm);
    }

    public RoadSection Section(RoadSectionId id)
    {
        var row = RowOf(_sections, id);
        var data = _sectionData[row];

        return new(
            id, data.Road, data.Start, data.End, data.TypeId, data.WidthMm, data.PlanMode, data.ProfileMode,
            data.Stroke, _conditions[row]);
    }

    /// <summary>The terraforming order of the section; none until one is remembered.</summary>
    public WorkOrderId? WorkOrderOf(RoadSectionId id)
    {
        var order = _workOrders[RowOf(_sections, id)];

        return order == default ? null : order;
    }

    public void RememberWorkOrder(RoadSectionId id, WorkOrderId order)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(order.Value, nameof(order));
        _workOrders[RowOf(_sections, id)] = order;
        Revision++;
    }

    /// <summary>The section leaves the ground as it is, or as the orders of others take it.</summary>
    public void ForgetWorkOrder(RoadSectionId id)
    {
        _workOrders[RowOf(_sections, id)] = default;
        Revision++;
    }

    /// <summary>The pillars of a footbridge section, in the order given (roads rule 9).</summary>
    /// <exception cref="ArgumentOutOfRangeException">A pillar is outside the map or before the start of its
    /// section.</exception>
    public void RememberPiers(RoadSectionId id, ReadOnlySpan<FootbridgePier> piers)
    {
        var row = RowOf(_sections, id);
        foreach (var pier in piers)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(pier.DistanceTenthMm, nameof(piers));
            ThrowIfOutsideTheMap(pier.Point);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(pier.Cell.Value, CellCount, nameof(piers));
        }

        _piers[row] = piers.ToArray();
        Revision++;
    }

    /// <summary>None for a section that was never given any.</summary>
    public ReadOnlySpan<FootbridgePier> PiersOf(RoadSectionId id) => _piers[RowOf(_sections, id)].Span;

    /// <summary>Whether there is such a section and it is not in a final state.</summary>
    public bool HasLiveSection(RoadSectionId id) =>
        _sections.TryGetRow(id, out var row) && !RoadSectionTransitions.IsFinal(_conditions[row].State);

    /// <summary>The section whose works will replace this one; none unless it is being replaced.</summary>
    public RoadSectionId? ReplacementOf(RoadSectionId id)
    {
        var replacement = _replacements[RowOf(_sections, id)];

        return replacement == default ? null : replacement;
    }

    /// <summary>
    /// The section is walked as built until <paramref name="replacement"/> is built, which ends it, or
    /// cancelled, which gives it back (roads rule 11).
    /// </summary>
    /// <exception cref="InvalidOperationException">No such section, or it cannot be replaced.</exception>
    public void Replace(RoadSectionId id, RoadSectionId replacement)
    {
        _ = RowOf(_sections, replacement);
        Transition(id, RoadSectionState.BeingReplaced);
        _replacements[RowOf(_sections, id)] = replacement;
    }

    /// <summary>The sections that <paramref name="from"/> was going to replace wait for <paramref name="to"/>.
    /// </summary>
    public void HandOverReplacements(RoadSectionId from, RoadSectionId to)
    {
        _ = RowOf(_sections, to);
        for (var row = 0; row < _sections.Count; row++)
        {
            if (_replacements[row] == from)
            {
                _replacements[row] = to;
            }
        }

        Revision++;
    }

    /// <summary>The sections a road groups, in ascending id order.</summary>
    public ReadOnlySpan<RoadSectionId> SectionsOf(RoadId road) => _sectionRoads.OwnedBy(road);

    public IReadOnlyList<RoadSectionId> SectionsInChunk(int chunk)
    {
        var segments = _chunks.SegmentsIn(chunk);
        var sections = new RoadSectionId[segments.Count];
        for (var i = 0; i < sections.Length; i++)
        {
            sections[i] = new(segments[i]);
        }

        return sections;
    }

    /// <exception cref="InvalidOperationException">No such section, or no such transition.</exception>
    public void Transition(RoadSectionId id, RoadSectionState target)
    {
        var row = RowOf(_sections, id);
        var before = _conditions[row].State;
        var next = RoadSectionTransitions.Apply(_conditions[row], target);

        if (RoadSectionTransitions.IsFinal(next.State))
        {
            _chunks.Remove(id.Value);
        }

        _conditions[row] = next;
        Revision++;
        if (!RoadTerraformingRequest.AreDrawnTheSame(before, next.State))
        {
            _pieces?.Edit(id, _sectionData[row].Start, _sectionData[row].End);
        }

        if (next.State != RoadSectionState.BeingReplaced)
        {
            _replacements[row] = default;
        }

        if (target is RoadSectionState.Built or RoadSectionState.Cancelled)
        {
            EndReplacementsBy(id, target);
        }
    }

    private void EndReplacementsBy(RoadSectionId replacement, RoadSectionState outcome)
    {
        for (var row = 0; row < _sections.Count; row++)
        {
            if (_replacements[row] != replacement)
            {
                continue;
            }

            var asBefore = _conditions[row].IsCut ? RoadSectionState.Cut : RoadSectionState.Built;
            Transition(_sections.Ids[row], outcome == RoadSectionState.Built ? RoadSectionState.Replaced : asBefore);
        }
    }

    /// <summary>
    /// The water cuts or reopens a section that stays in its state. A built one is cut by a transition.
    /// </summary>
    public void SetWaterCut(RoadSectionId id, bool isCut)
    {
        var row = RowOf(_sections, id);
        var condition = _conditions[row];
        if (condition.State is not (RoadSectionState.BeingReplaced or RoadSectionState.Dismantling))
        {
            throw new InvalidOperationException($"A section in {condition.State} is not cut without leaving it.");
        }

        _conditions[row] = condition with { IsCut = isCut };
        Revision++;
    }

    /// <summary>
    /// Ends a section as split and adds what is left of it, in the condition it had. All or nothing.
    /// </summary>
    public IReadOnlyList<RoadSectionId> Split(RoadSectionId id, ReadOnlySpan<RoadSectionDraft> parts)
    {
        var condition = _conditions[RowOf(_sections, id)];
        var replacement = _replacements[RowOf(_sections, id)];

        // Called for its check alone, before anything is validated or written.
        _ = RoadSectionTransitions.Apply(condition, RoadSectionState.Split);
        var axes = new Mm2[parts.Length][];
        for (var i = 0; i < parts.Length; i++)
        {
            axes[i] = AxisOf(parts[i]);
        }

        Transition(id, RoadSectionState.Split);
        var added = new RoadSectionId[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            added[i] = Insert(parts[i], axes[i], condition);
            _replacements[_sections.Count - 1] = replacement;
        }

        return added;
    }

    public void RemoveSection(RoadSectionId id)
    {
        var row = RowOf(_sections, id);
        if (!RoadSectionTransitions.IsFinal(_conditions[row].State))
        {
            _chunks.Remove(id.Value);
        }

        _pieces?.Edit(id, _sectionData[row].Start, _sectionData[row].End);
        _sections.MarkRemoved(row);
        _sections.Compact();
        Revision++;
    }

    private static int RowOf<TId>(EntityTable<TId> table, TId id)
        where TId : unmanaged, IEntityId<TId> =>
        table.TryGetRow(id, out var row)
            ? row
            : throw new InvalidOperationException($"There is no {typeof(TId).Name} {id.Value}.");

    private RoadSectionId Insert(in RoadSectionDraft draft, Mm2[] axis, RoadSectionCondition condition)
    {
        var id = _sections.Add();
        var row = _sections.Count - 1;
        _sectionRoads.SetOwner(row, draft.Road);
        _sectionData[row] = draft;
        _conditions[row] = condition;
        _axes[row] = axis;
        _workOrders[row] = default;
        _replacements[row] = default;
        _piers[row] = default;
        _chunks.Add(id.Value, axis);
        Revision++;
        _pieces?.Edit(id, draft.Start, draft.End);

        return id;
    }

    // Everything that can refuse a draft is checked here, before any table is written.
    private Mm2[] AxisOf(in RoadSectionDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft.Stroke, nameof(draft));
        ArgumentOutOfRangeException.ThrowIfNegative(draft.TypeId, nameof(draft));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(draft.WidthMm, nameof(draft));
        _ = RowOf(_roads, draft.Road);
        var points = draft.Stroke.Points;
        if (points[0].Position != Node(draft.Start).Position || points[^1].Position != Node(draft.End).Position)
        {
            throw new ArgumentException("The stroke does not go from the start node to the end node.", nameof(draft));
        }

        var axis = new List<Mm2> { points[0].Position };
        for (var i = 0; i < draft.Stroke.Primitives.Length; i++)
        {
            AppendChords(axis, points[i].Position, points[i + 1].Position, draft.Stroke.Primitives[i].SagittaMm);
        }

        return [.. axis];
    }

    // The start is already in the axis.
    private void AppendChords(List<Mm2> axis, Mm2 start, Mm2 end, int sagittaMm)
    {
        var vertices = new Mm2[ArcSampling.ChordCount(start, end, sagittaMm) + 1];
        ArcSampling.WriteVertices(start, end, sagittaMm, vertices);
        for (var i = 1; i < vertices.Length; i++)
        {
            ThrowIfOutsideTheMap(vertices[i]);
            axis.Add(vertices[i]);
        }
    }

    private long CellCount => (_mapWidthMm / GridResolve.CellSizeMm) * (_mapDepthMm / GridResolve.CellSizeMm);

    private void ThrowIfOutsideTheMap(Mm2 point)
    {
        if (!IsOnTheMap(point))
        {
            throw new ArgumentOutOfRangeException(nameof(point), point, "The network leaves the map.");
        }
    }

    private readonly record struct NodeData(Mm2 Position, int HeightTenthMm);
}
