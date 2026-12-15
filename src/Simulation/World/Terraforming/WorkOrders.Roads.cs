using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The road an order is of and the nodes its segment ends at; the default value is no road.</summary>
internal readonly record struct RoadSite(RoadGroupId Group, ImmutableArray<RoadNodeCells> Nodes = default);

// What the orders say to each other: overlap, the groups of the roads and the nodes they share
// (terraforming, rules 9 and 11; roads, rule 6).
public sealed partial class WorkOrders
{
    /// <summary>Records the nodes the order of a road ends at, with their cells.</summary>
    internal void JoinNodes(WorkOrderId order, ImmutableArray<RoadNodeCells> nodes)
    {
        if (nodes.IsDefaultOrEmpty || !_table.TryGetRow(order, out var row))
        {
            return;
        }

        _nodeCells[row] =
        [
            .. nodes.SelectMany(node => node.Cells.Select(cell => new NodeCell(node.NodeId, cell.Value)))
                .Distinct()
                .OrderBy(cell => cell.Node)
                .ThenBy(cell => cell.Cell),
        ];
    }

    /// <summary>The road the order is of; the default value if none.</summary>
    public RoadGroupId RoadGroupOf(WorkOrderId id) =>
        _table.TryGetRow(id, out var row) ? new RoadGroupId(_roadGroups[row]) : default;

    /// <summary>Whether an unfinished order that does not go together with the site holds the cell.</summary>
    internal bool IsOverlapped(CellIndex cell, in RoadSite site)
    {
        foreach (var row in _table.LiveRows)
        {
            if (IsUnfinishedAt(row, cell) && !GoesWith(row, cell, site))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether an unfinished order that goes with the site already holds the cell, which is then its
    /// own to change: the order with the lower id (roads, rule 6).</summary>
    internal bool IsOfEarlierSegment(CellIndex cell, in RoadSite site)
    {
        foreach (var row in _table.LiveRows)
        {
            if (IsUnfinishedAt(row, cell) && GoesWith(row, cell, site))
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
            if (!IsUnfinishedAt(row, planned.Cell) || !GoesWith(row, planned.Cell, site))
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
    /// road, or the cell is of a node both end at. An order of no road goes with nothing.</summary>
    internal bool GoesWith(WorkOrderId order, CellIndex cell, in RoadSite site) =>
        _table.TryGetRow(order, out var row) && GoesWith(row, cell, site);

    private bool GoesWith(int row, CellIndex cell, in RoadSite site)
    {
        if (site.Group == default || _roadGroups[row] == 0)
        {
            return false;
        }

        if (_roadGroups[row] == site.Group.Value)
        {
            return true;
        }

        if (site.Nodes.IsDefault || _nodeCells[row].IsDefault)
        {
            return false;
        }

        foreach (var node in site.Nodes)
        {
            if (node.Cells.Contains(cell)
                && _nodeCells[row].BinarySearch(new NodeCell(node.NodeId, cell.Value), NodeCell.Order) >= 0)
            {
                return true;
            }
        }

        return false;
    }

    // A cell of a node the order ends at, sorted by node and then by cell.
    private readonly record struct NodeCell(long Node, int Cell)
    {
        public static readonly Comparer<NodeCell> Order = Comparer<NodeCell>.Create(
            static (left, right) => (left.Node, left.Cell).CompareTo((right.Node, right.Cell)));
    }
}
