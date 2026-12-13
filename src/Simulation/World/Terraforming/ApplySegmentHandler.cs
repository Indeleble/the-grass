using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Applies <see cref="ApplySegmentCommand"/>: all the cells of the segment or none.</summary>
public sealed class ApplySegmentHandler(
    ITerrainReader terrain, ITerrainEditor editor, WorkOrders orders, StockpileSurplus surplus, IStorageSites storage)
    : ICommandHandler<ApplySegmentCommand>
{
    public CommandResult Validate(in ApplySegmentCommand command, in CommandContext context)
    {
        if (!IsPendingEarthwork(command.Segment, out var segment))
        {
            return new CommandResult(false, SegmentRejections.NotPending);
        }

        var isValid = editor.CanApply(EditOf(segment, command), out var reason);
        return new CommandResult(isValid, reason);
    }

    public long Apply(in ApplySegmentCommand command, in CommandContext context)
    {
        orders.Segments.TryGet(command.Segment, out var segment);
        var edit = EditOf(segment, command);
        var volumes = editor.Apply(edit);

        // Before the order finishes, so that its own footprint still takes no stockpile.
        if (segment.Task == SegmentTask.Cut)
        {
            foreach (var closure in surplus.Deposit(new Excavated(edit.Cells, volumes), storage))
            {
                StockpileHandler.KeepOccupancy(editor, closure);
            }
        }

        // Each move is refused when it does not apply: the order is already started, or has segments left.
        orders.TryMove(segment.Order, WorkOrderState.Started);
        orders.TryMove(segment.Id, SegmentState.InProgress);
        orders.TryMove(segment.Id, SegmentState.Finished);
        orders.TryMove(segment.Order, WorkOrderState.Finished);
        return 0;
    }

    private bool IsPendingEarthwork(SegmentId id, out Segment segment) =>
        orders.Segments.TryGet(id, out segment)
        && segment is { State: SegmentState.Pending, Task: SegmentTask.Cut or SegmentTask.Fill }
        && orders.TryGetState(segment.Order, out var state)
        && state is WorkOrderState.ConfirmedNotStarted or WorkOrderState.Started;

    // The thickness is what separates the cell from its target now; a cell already there or past it stays.
    private TerrainEdit EditOf(in Segment segment, in ApplySegmentCommand command)
    {
        var isCut = segment.Task == SegmentTask.Cut;
        var changes = new List<CellThickness>();
        foreach (var (cell, target) in orders.Segments.CellsOf(segment.Id))
        {
            var rise = (long)target.Units - terrain.Surface(cell).Units;
            var thickness = isCut ? -rise : rise;
            if (thickness > 0)
            {
                changes.Add(new CellThickness(cell, checked((int)thickness)));
            }
        }

        ReadOnlyMemory<CellThickness> cells = changes.ToArray();
        return isCut ? TerrainEdit.Excavation(cells) : TerrainEdit.Fill(cells, command.Substrate, command.HasSoil);
    }
}
