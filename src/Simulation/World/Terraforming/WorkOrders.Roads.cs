using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The road an order is of and the nodes its segment shares cells at, which are those it ends at and those under
/// its platforms; the default value is no road.</summary>
/// <param name="Without">The orders given up for this one, which count as gone already. Only the state knows them: an
/// order priced over a capture replaces none.</param>
internal readonly record struct RoadSite(
    RoadGroupId Group, ImmutableArray<RoadNodeCells> Nodes = default, ImmutableArray<WorkOrderId> Without = default)
{
    public bool Counts(WorkOrderId order) => Without.IsDefaultOrEmpty || !Without.Contains(order);
}

// What the orders say to each other: overlap, the groups of the roads and the nodes they share
// (terraforming, rules 9 and 11; roads, rule 6).
public sealed partial class WorkOrders : IWorkOrderSites
{
    // The port is internal and its members are explicit, so the orders keep their own internal methods.
    bool IWorkOrderSites.IsOverlapped(CellIndex cell, in RoadSite site) => IsOverlapped(cell, site);

    bool IWorkOrderSites.IsOfEarlierSegment(CellIndex cell, in RoadSite site) => IsOfEarlierSegment(cell, site);

    bool IWorkOrderSites.IsPlannedByRoad(in RoadSite site, in TargetCell planned) =>
        IsPlannedByRoad(site, planned);

    bool IWorkOrderSites.GoesWith(WorkOrderId order, CellIndex cell, in RoadSite site) =>
        GoesWith(order, cell, site);

    IEnumerable<StandingWall> IWorkOrderSites.FinishedWalls() => StandingWalls.Finished(this);

    /// <summary>Records the nodes of the order of a road, with their cells.</summary>
    internal void JoinNodes(WorkOrderId order, ImmutableArray<RoadNodeCells> nodes)
    {
        if (nodes.IsDefaultOrEmpty || !_table.TryGetRow(order, out var row))
        {
            return;
        }

        _nodeCells[row] = RoadTie.CellsOf(nodes);
    }

    /// <summary>The nodes the order of a road was recorded with; none if there is no such order.</summary>
    internal ImmutableArray<RoadNodeCells> NodesOf(WorkOrderId order) =>
        _table.TryGetRow(order, out var row) && !_nodeCells[row].IsDefaultOrEmpty
            ? [.. _nodeCells[row].GroupBy(cell => cell.Node)
                .Select(node => new RoadNodeCells(node.Key, [.. node.Select(cell => new CellIndex(cell.Cell))]))]
            : [];

    /// <summary>The cells of the order and the levels its own cuts and fills take them to. An emptying has the
    /// surface as it is and a wall or a demolition a crown, which are no levels of the ground; what closes a
    /// cancelled order is not what it was asked for.</summary>
    internal bool TryGetRoadFootprint(WorkOrderId id, [NotNullWhen(true)] out RoadWorkOrderFootprint? footprint)
    {
        if (!_table.TryGetRow(id, out var row))
        {
            footprint = null;
            return false;
        }

        footprint = new RoadWorkOrderFootprint(
            [.. _footprints[row].Distinct().Select(cell => new CellIndex(cell))], TargetLevelsOf(id));
        return true;
    }

    private ImmutableArray<TargetCell> TargetLevelsOf(WorkOrderId id)
    {
        // The segments of an order come by ascending id, so the last one to name a cell prevails.
        var levels = new SortedDictionary<int, TargetCell>();
        foreach (var segmentId in Segments.Of(id))
        {
            Segments.TryGet(segmentId, out var segment);
            if (segment is not { IsClosing: false, Task: SegmentTask.Cut or SegmentTask.Fill })
            {
                continue;
            }

            foreach (var target in Segments.CellsOf(segmentId))
            {
                levels[target.Cell.Value] = target;
            }
        }

        return [.. levels.Values];
    }

    /// <summary>The road the order is of; the default value if none.</summary>
    public RoadGroupId RoadGroupOf(WorkOrderId id) =>
        _table.TryGetRow(id, out var row) ? new RoadGroupId(_roadGroups[row]) : default;

    /// <summary>Whether an unfinished order that does not go together with the site holds the cell.</summary>
    internal bool IsOverlapped(CellIndex cell, in RoadSite site)
    {
        foreach (var row in _table.LiveRows)
        {
            if (IsInTheWayAt(row, cell, site) && !GoesWith(row, cell, site))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether an unfinished order that goes with the site already holds the cell, which is then its
    /// own to change: the order with the lower id (roads, rule 6). One that left the cell to an order given up for the
    /// site does not count, or nobody would change it.</summary>
    internal bool IsOfEarlierSegment(CellIndex cell, in RoadSite site)
    {
        foreach (var row in _table.LiveRows)
        {
            if (IsInTheWayAt(row, cell, site) && GoesWith(row, cell, site)
                && (Changes(_table.IdAt(row), cell) || !WasChangedByOneGivenUp(cell, site)))
            {
                return true;
            }
        }

        return false;
    }

    // A cancelled order keeps its segments, so it is the same before and after giving it up.
    private bool WasChangedByOneGivenUp(CellIndex cell, in RoadSite site)
    {
        foreach (var order in site.Without.IsDefault ? [] : site.Without)
        {
            if (Changes(order, cell))
            {
                return true;
            }
        }

        return false;
    }

    // By digging or filling: emptying a stockpile leaves the ground as it is.
    private bool Changes(WorkOrderId order, CellIndex cell)
    {
        foreach (var id in Segments.Of(order))
        {
            Segments.TryGet(id, out var segment);
            if (segment.Task is SegmentTask.Cut or SegmentTask.Fill && HasCell(id, cell))
            {
                return true;
            }
        }

        return false;
    }

    private bool HasCell(SegmentId segment, CellIndex cell)
    {
        foreach (var target in Segments.CellsOf(segment))
        {
            if (target.Cell == cell)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether an unfinished order that goes with the site already takes the cell to that level.
    /// </summary>
    internal bool IsPlannedByRoad(in RoadSite site, in TargetCell planned)
    {
        foreach (var row in _table.LiveRows)
        {
            if (!IsInTheWayAt(row, planned.Cell, site) || !GoesWith(row, planned.Cell, site))
            {
                continue;
            }

            foreach (var segment in Segments.Of(_table.IdAt(row)))
            {
                if (Segments.CellsOf(segment).Contains(planned))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>The orders that share their earth with this one, itself among them, by ascending id.</summary>
    internal IReadOnlyList<WorkOrderId> SharingEarthWith(WorkOrderId id)
    {
        var group = RoadGroupOf(id);
        if (group == default)
        {
            return BatchMatesOf(id);
        }

        var members = new List<WorkOrderId>();
        foreach (var row in _table.LiveRows)
        {
            if (_roadGroups[row] == group.Value)
            {
                members.Add(_table.IdAt(row));
            }
        }

        return members;
    }

    /// <summary>Whether what the order has in a cell does not get in the way of the site: it is of the same
    /// road, or the cell is of a node of both. An order of no road goes with nothing.</summary>
    internal bool GoesWith(WorkOrderId order, CellIndex cell, in RoadSite site) =>
        _table.TryGetRow(order, out var row) && GoesWith(row, cell, site);

    private bool IsInTheWayAt(int row, CellIndex cell, in RoadSite site) =>
        IsUnfinishedAt(row, cell) && site.Counts(_table.IdAt(row));

    private bool GoesWith(int row, CellIndex cell, in RoadSite site) => TieAt(row).GoesWith(cell, site);

    private RoadTie TieAt(int row) => new(_roadGroups[row], _nodeCells[row]);

    /// <summary>What is published of the orders, by ascending id: the unfinished ones, and the ended ones of a road,
    /// whose walls still go with it.</summary>
    internal ImmutableArray<PublishedWorkOrder> OrdersToPublish()
    {
        var published = ImmutableArray.CreateBuilder<PublishedWorkOrder>();
        foreach (var row in _table.LiveRows)
        {
            if (IsPublished(row))
            {
                published.Add(Published(row));
            }
        }

        return published.ToImmutable();
    }

    /// <summary>Whether <see cref="OrdersToPublish"/> would give the same again.</summary>
    internal bool StillPublishes(ImmutableArray<PublishedWorkOrder> published)
    {
        var at = 0;
        foreach (var row in _table.LiveRows)
        {
            if (IsPublished(row) && (at == published.Length || !IsStillTrue(published[at++], row)))
            {
                return false;
            }
        }

        return at == published.Length;
    }

    /// <summary>The excavation shapes to publish, order by order by ascending id: ended orders keep theirs, since
    /// what they dug stays; an order cancelled without having dug has none.</summary>
    internal ImmutableArray<ExcavationShape> ExcavationsToPublish()
    {
        var published = ImmutableArray.CreateBuilder<ExcavationShape>();
        foreach (var row in _table.LiveRows)
        {
            if (ShowsExcavations(row))
            {
                published.AddRange(_shapes[row]);
            }
        }

        return published.ToImmutable();
    }

    /// <summary>Whether <see cref="ExcavationsToPublish"/> would give the same again; without allocating.</summary>
    internal bool StillPublishesExcavations(ImmutableArray<ExcavationShape> published)
    {
        var at = 0;
        foreach (var row in _table.LiveRows)
        {
            if (!ShowsExcavations(row))
            {
                continue;
            }

            foreach (var shape in _shapes[row])
            {
                // A shape keeps its arrays, so their references tell.
                if (at == published.Length || published[at++] != shape)
                {
                    return false;
                }
            }
        }

        return at == published.Length;
    }

    private bool ShowsExcavations(int row) =>
        !_shapes[row].IsDefaultOrEmpty && (_states[row] != WorkOrderState.Cancelled || HasDug(row));

    // The ground changes when a segment is finished, never before.
    private bool HasDug(int row)
    {
        foreach (var id in Segments.Of(_table.IdAt(row)))
        {
            Segments.TryGet(id, out var segment);
            if (segment is { Task: SegmentTask.Cut, State: SegmentState.Finished })
            {
                return true;
            }
        }

        return false;
    }

    private bool IsPublished(int row) => !IsEnded(row) || _roadGroups[row] != 0;

    private PublishedWorkOrder Published(int row)
    {
        var id = _table.IdAt(row);
        if (IsEnded(row))
        {
            return new PublishedWorkOrder(id, false, TieAt(row), [], [], []);
        }

        var targets = ImmutableArray.CreateBuilder<TargetCell>();
        foreach (var segment in Segments.Of(id))
        {
            targets.AddRange(Segments.CellsOf(segment));
        }

        return new PublishedWorkOrder(
            id, true, TieAt(row), _footprints[row], [.. Segments.Of(id)], targets.ToImmutable());
    }

    // Footprints and node cells are replaced whole when they change, so their references tell.
    private bool IsStillTrue(PublishedWorkOrder published, int row)
    {
        var id = _table.IdAt(row);
        if (published.Id != id.Value || published.IsUnfinished == IsEnded(row) || published.Road != TieAt(row))
        {
            return false;
        }

        return IsEnded(row)
            || (published.Footprint == _footprints[row] && published.Segments.AsSpan().SequenceEqual(Segments.Of(id)));
    }

    /// <summary>The road of an order and the cells of its nodes: all it takes to say whether it goes with a site,
    /// whether asked of the state or of what was published.</summary>
    internal readonly record struct RoadTie(long Group, ImmutableArray<NodeCell> NodeCells)
    {
        /// <summary>The cells of some nodes, sorted as a tie keeps them.</summary>
        public static ImmutableArray<NodeCell> CellsOf(ImmutableArray<RoadNodeCells> nodes) =>
        [
            .. nodes.SelectMany(node => node.Cells.Select(cell => new NodeCell(node.NodeId, cell.Value)))
                .Distinct()
                .OrderBy(cell => cell.Node)
                .ThenBy(cell => cell.Cell),
        ];

        /// <summary>Whether the site is of the same road, or the cell is of a node of both or of one where the site cuts
        /// this road. The later of the two may have laid a platform there the other did not know of, so a cell of the node
        /// for one of them is for both. An order of no road goes with nothing.</summary>
        public bool GoesWith(CellIndex cell, in RoadSite site)
        {
            if (site.Group == default || Group == 0)
            {
                return false;
            }

            if (Group == site.Group.Value)
            {
                return true;
            }

            if (site.Nodes.IsDefault)
            {
                return false;
            }

            foreach (var node in site.Nodes)
            {
                if (IsAt(node, cell))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsAt(in RoadNodeCells node, CellIndex cell) => node.Cells.Contains(cell)
            ? node.CutGroup.Value == Group || EndsAt(node.NodeId)
            : Has(node.NodeId, cell);

        private bool Has(long node, CellIndex cell) =>
            !NodeCells.IsDefault && NodeCells.BinarySearch(new NodeCell(node, cell.Value), NodeCell.Order) >= 0;

        private bool EndsAt(long node)
        {
            if (NodeCells.IsDefault)
            {
                return false;
            }

            // Before every cell of the node, so what is searched for is never found but where it would go.
            var first = ~NodeCells.BinarySearch(new NodeCell(node, -1), NodeCell.Order);
            return first < NodeCells.Length && NodeCells[first].Node == node;
        }
    }

    // A cell of a node of the order, sorted by node and then by cell.
    internal readonly record struct NodeCell(long Node, int Cell)
    {
        public static readonly Comparer<NodeCell> Order = Comparer<NodeCell>.Create(
            static (left, right) => (left.Node, left.Cell).CompareTo((right.Node, right.Cell)));
    }
}
