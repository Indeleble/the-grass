using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

// The borders a cancellation left as they are.
public sealed partial class WorkOrders
{
    /// <summary>Keeps a border that a cancellation left as it is; the order has to be closing.</summary>
    /// <returns>False, and nothing changes, if the order is not closing.</returns>
    public bool AddOpenStep(WorkOrderId order, OpenStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        if (!_table.TryGetRow(order, out var row) || _states[row] != WorkOrderState.Closing)
        {
            return false;
        }

        _openSteps[row] = [.. OpenStepsAt(row).Append(step).OrderBy(one => one.Edge)];
        return true;
    }

    /// <summary>The open steps an order left, by edge.</summary>
    public ImmutableArray<OpenStep> OpenStepsOf(WorkOrderId order) =>
        _table.TryGetRow(order, out var row) ? OpenStepsAt(row) : [];

    private ImmutableArray<OpenStep> OpenStepsAt(int row) => _openSteps[row].IsDefault ? [] : _openSteps[row];

    /// <summary>The open step that has the cell among its cells or as its edge, with the cause that holds now.
    /// Reading does not change the state.</summary>
    /// <param name="currentCause">Works out the cause that holds now from the one kept.</param>
    public bool TryGetOpenStepAt(CellIndex cell, Func<OpenStep, OpenStepCause> currentCause, out OpenStep step)
    {
        ArgumentNullException.ThrowIfNull(currentCause);
        foreach (var row in _table.LiveRows)
        {
            var kept = OpenStepsAt(row).FirstOrDefault(one => one.Edge.Cell == cell || one.Cells.Contains(cell));
            if (kept is not null)
            {
                step = kept with { Cause = currentCause(kept) };
                return true;
            }
        }

        step = null!;
        return false;
    }

    /// <summary>Takes the cells out of every open step: another order left them without a vertical drop or
    /// covered them. A step with no cells left ends; one with some goes on in them.</summary>
    public void ClearOpenSteps(IReadOnlySet<CellIndex> resolved)
    {
        ArgumentNullException.ThrowIfNull(resolved);
        foreach (var row in _table.LiveRows)
        {
            if (OpenStepsAt(row).Length > 0)
            {
                _openSteps[row] =
                [
                    .. OpenStepsAt(row)
                        .Select(one => one with { Cells = [.. one.Cells.Where(cell => !resolved.Contains(cell))] })
                        .Where(one => !one.Cells.IsEmpty),
                ];
            }
        }
    }
}
