using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Applies <see cref="ApplySegmentCommand"/>: all the cells of the segment or none.</summary>
public sealed class ApplySegmentHandler(
    ITerrainReader terrain, ITerrainEditor editor, WorkOrders orders, StockpileSurplus surplus, IStorageSites storage,
    TerraformingParameters parameters)
    : ICommandHandler<ApplySegmentCommand>
{
    public CommandResult Validate(in ApplySegmentCommand command, in CommandContext context)
    {
        if (!IsPendingWork(command.Segment, out var segment))
        {
            return new CommandResult(false, SegmentRejections.NotPending);
        }

        foreach (var edit in EditsOf(segment, command))
        {
            if (!editor.CanApply(edit, out var reason))
            {
                return new CommandResult(false, reason);
            }
        }

        return new CommandResult(true, ReasonCode.None);
    }

    public long Apply(in ApplySegmentCommand command, in CommandContext context)
    {
        orders.Segments.TryGet(command.Segment, out var segment);
        foreach (var edit in EditsOf(segment, command))
        {
            var volumes = editor.Apply(edit);

            // Before the order finishes, so that its own footprint still takes no stockpile.
            if (segment.Task == SegmentTask.Cut)
            {
                Deposit(segment, new Excavated(edit.Cells, volumes));
            }
        }

        // Each move is refused when it does not apply: the order is already started, or has segments left.
        orders.TryMove(segment.Order, WorkOrderState.Started);
        orders.TryMove(segment.Id, SegmentState.InProgress);
        orders.TryMove(segment.Id, SegmentState.Finished);
        orders.TryMove(segment.Order, WorkOrderState.Finished);
        RaiseWalls(segment.Id);

        // A fill or a wall applied without a reservation leaves nothing to keep its material for.
        if (segment.Task is SegmentTask.Fill or SegmentTask.Wall)
        {
            CommittedEarth.ReleaseIfUnwanted(orders, segment.Order, storage, surplus.Materials);
        }

        return 0;
    }

    // A finished wall counts as ground up to its crown and never lowers it, so the rise of its cell is worked
    // out again whenever the ground of the cell changes (rule 9).
    private void RaiseWalls(SegmentId finished)
    {
        var walls = new StandingWalls(terrain.Shape, StandingWalls.Finished(orders));
        var rises = new List<CellThickness>();
        foreach (var (cell, _) in orders.Segments.CellsOf(finished))
        {
            if (walls.TryGetCrown(cell, out var crown))
            {
                rises.Add(new CellThickness(cell, Math.Max(0, crown.Units - terrain.Surface(cell).Units)));
            }
        }

        if (rises.Count > 0)
        {
            editor.Apply(TerrainEdit.ObstacleRise(rises.ToArray()));
        }
    }

    private void Deposit(in Segment cut, in Excavated excavated)
    {
        var claim = new EarthClaim(
            CommittedEarth.GroupOf(orders, cut.Order),
            cut.Id,
            CommittedEarth.WantedEarth(terrain, orders, cut.Order, surplus.Materials),
            CommittedEarth.WantedStone(orders, parameters, cut.Order, surplus.Materials));
        var deposit = surplus.Deposit(excavated, storage, claim);
        orders.Segments.Keep(cut.Id, deposit.Committed);
        foreach (var closure in deposit.Closures)
        {
            StockpileHandler.KeepOccupancy(editor, closure);
        }
    }

    // The thickness is what separates the cell from its target now; a cell already there or past it stays.
    internal static List<CellThickness> LeftToGo(
        ITerrainReader terrain, ReadOnlySpan<TargetCell> cells, bool isCut)
    {
        var changes = new List<CellThickness>();
        foreach (var (cell, target) in cells)
        {
            var rise = (long)target.Units - terrain.Surface(cell).Units;
            var thickness = isCut ? -rise : rise;
            if (thickness > 0)
            {
                changes.Add(new CellThickness(cell, checked((int)thickness)));
            }
        }

        changes.Sort((left, right) => left.Cell.Value.CompareTo(right.Cell.Value));
        return changes;
    }

    private bool IsPendingWork(SegmentId id, out Segment segment) =>
        orders.Segments.TryGet(id, out segment)
        && segment is { State: SegmentState.Pending, Task: SegmentTask.Cut or SegmentTask.Fill or SegmentTask.Wall }
        && orders.TryGetState(segment.Order, out var state)
        && state is WorkOrderState.ConfirmedNotStarted or WorkOrderState.Started;

    // A wall moves no earth. A fill with its earth reserved lays it; without it, the material of the command.
    private List<TerrainEdit> EditsOf(in Segment segment, in ApplySegmentCommand command)
    {
        if (segment.Task == SegmentTask.Wall)
        {
            return [];
        }

        var isCut = segment.Task == SegmentTask.Cut;
        if (!isCut && orders.Segments.ReservationOf(segment.Id) is { } reservation)
        {
            return EditsOf(reservation.Layers);
        }

        ReadOnlyMemory<CellThickness> cells =
            LeftToGo(terrain, orders.Segments.CellsOf(segment.Id), isCut).ToArray();
        return [isCut ? TerrainEdit.Excavation(cells) : TerrainEdit.Fill(cells, command.Substrate, command.HasSoil)];
    }

    // An edit lays one material, so the layers go by their height in the cell, the lowest first.
    private static List<TerrainEdit> EditsOf(ImmutableArray<FillLayer> layers) =>
    [
        .. layers
            .GroupBy(layer => layer.Cell)
            .SelectMany(cell => cell.Select((layer, height) => (Height: height, Layer: layer)))
            .GroupBy(entry => (entry.Height, entry.Layer.Substrate, entry.Layer.HasSoil))
            .OrderBy(group => group.Key)
            .Select(group => TerrainEdit.Fill(
                group.Select(entry => new CellThickness(entry.Layer.Cell, entry.Layer.Units)).ToArray(),
                group.Key.Substrate,
                group.Key.HasSoil)),
    ];
}
