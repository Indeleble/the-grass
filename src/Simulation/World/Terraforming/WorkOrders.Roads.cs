using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

// What the orders say to each other: overlap and the groups of the roads (terraforming, rule 11; roads,
// rule 6).
public sealed partial class WorkOrders
{
    /// <summary>The road the order is of; the default value if none.</summary>
    public RoadGroupId RoadGroupOf(WorkOrderId id) =>
        _table.TryGetRow(id, out var row) ? new RoadGroupId(_roadGroups[row]) : default;

    /// <summary>Whether an unfinished order that is not of the group holds the cell: every order overlaps an
    /// order of no road.</summary>
    internal bool IsOverlapped(CellIndex cell, RoadGroupId group)
    {
        foreach (var row in _table.LiveRows)
        {
            if (IsUnfinishedAt(row, cell) && (group == default || _roadGroups[row] != group.Value))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether an unfinished order of the same road already holds the cell, which is then its own to
    /// change (roads, rule 6).</summary>
    internal bool IsOfEarlierSegment(CellIndex cell, RoadGroupId group)
    {
        foreach (var row in _table.LiveRows)
        {
            if (group != default && _roadGroups[row] == group.Value && IsUnfinishedAt(row, cell))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether an unfinished order of the road already takes the cell to that level.</summary>
    internal bool IsPlannedByRoad(RoadGroupId group, in TargetCell planned)
    {
        foreach (var row in _table.LiveRows)
        {
            if (group == default || _roadGroups[row] != group.Value || !IsUnfinishedAt(row, planned.Cell))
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
            return [id];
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
}
