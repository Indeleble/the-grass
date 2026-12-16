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
    TerraformingParameters parameters, ClearingOfStores? clearing = null)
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
        if (segment.Task == SegmentTask.Emptying && !Empty(segment))
        {
            return 0;
        }

        foreach (var edit in EditsOf(segment, command))
        {
            var volumes = editor.Apply(edit);

            // Before the order finishes, so that its own footprint still takes no stockpile.
            if (segment.Task == SegmentTask.Cut)
            {
                Deposit(segment, new Excavated(edit.Cells, volumes));
            }
        }

        if (segment.Task == SegmentTask.Demolition)
        {
            TakeDown(segment.Id);
        }

        // Each move is refused when it does not apply: the order is already started, or has segments left.
        orders.TryMove(segment.Order, WorkOrderState.Started);
        orders.TryMove(segment.Id, SegmentState.InProgress);
        orders.TryMove(segment.Id, SegmentState.Finished);
        orders.TryMove(segment.Order, WorkOrderState.Finished);
        RaiseWalls(segment);

        // The last batter of a closing order ends it (rule 12).
        if (orders.TryMove(segment.Order, WorkOrderState.Cancelled))
        {
            CommittedEarth.ReleaseIfUnwanted(orders, segment.Order, storage, surplus.Materials);
        }

        // A fill or a wall applied without a reservation leaves nothing to keep its material for.
        if (segment.Task is SegmentTask.Fill or SegmentTask.Wall)
        {
            CommittedEarth.ReleaseIfUnwanted(orders, segment.Order, storage, surplus.Materials);
        }

        return 0;
    }

    // Whether the store is empty now. Under water it waits there (rule 14); with no room elsewhere it stays pending,
    // as nothing is ever lost. A store that is gone already leaves nothing to do.
    private bool Empty(in Segment emptying)
    {
        var cells = orders.Segments.CellsOf(emptying.Id).ToArray().Select(target => target.Cell).ToArray();
        var footprint = EmptyingFootprint(emptying.Order);
        foreach (var store in clearing!.StoresOn(cells))
        {
            var result = clearing.Clear(store.Site, footprint, storage, orders);
            foreach (var edit in result.Edits)
            {
                StockpileHandler.KeepOccupancy(editor, edit);
            }

            if (result.Outcome == ClearingOutcome.UnderWater)
            {
                orders.TryMove(emptying.Id, SegmentState.Underwater);
            }

            if (result.Outcome != ClearingOutcome.Cleared)
            {
                return false;
            }
        }

        return true;
    }

    // What the order treads on: the stores that go away with it are no place to carry anything to.
    private List<CellIndex> EmptyingFootprint(WorkOrderId order) =>
    [
        .. orders.Segments.Of(order).ToArray()
            .Where(id => orders.Segments.TryGet(id, out var other) && other.Task == SegmentTask.Emptying)
            .SelectMany(id => orders.Segments.CellsOf(id).ToArray().Select(target => target.Cell)),
    ];

    // A segment that touches a store waits for its emptying to finish (rule 3, point 1).
    private bool WaitsForEmptying(in Segment segment)
    {
        HashSet<CellIndex>? cells = null;
        foreach (var id in orders.Segments.Of(segment.Order).ToArray())
        {
            orders.Segments.TryGet(id, out var other);
            if (other.Task != SegmentTask.Emptying
                || other.State is SegmentState.Finished or SegmentState.Cancelled)
            {
                continue;
            }

            // Only built once the order has a store to wait for, which most never have.
            cells ??= orders.Segments.CellsOf(segment.Id).ToArray().Select(target => target.Cell).ToHashSet();
            if (orders.Segments.CellsOf(id).ToArray().Any(target => cells.Contains(target.Cell)))
            {
                return true;
            }
        }

        return false;
    }

    // A finished wall counts as ground up to its crown and never lowers it, so the rise of its cell is worked
    // out again whenever the ground of the cell changes (rule 9), and goes with the last wall in it.
    private void RaiseWalls(in Segment finished)
    {
        var walls = new StandingWalls(terrain.Shape, StandingWalls.Finished(orders));
        var rises = new List<CellThickness>();
        foreach (var (cell, _) in orders.Segments.CellsOf(finished.Id))
        {
            var isWalled = walls.TryGetCrown(cell, out var crown);
            if (isWalled || finished.Task == SegmentTask.Demolition)
            {
                var rise = isWalled ? Math.Max(0, crown.Units - terrain.Surface(cell).Units) : 0;
                rises.Add(new CellThickness(cell, rise));
            }
        }

        if (rises.Count > 0)
        {
            editor.Apply(TerrainEdit.ObstacleRise(rises.ToArray()));
        }
    }

    // The material the built wall still had reserved is freed where it is; only the rest enters a stockpile,
    // so that none of it counts twice.
    private void TakeDown(SegmentId demolition)
    {
        WallDemolition.TryFindStanding(orders, demolition, out var wall, out var section);
        var built = section.Segment;
        var need = CommittedEarth.WallNeeds(orders, parameters, wall.Order).First(one => one.Segment == built);
        var quantity = need.Quantity - Free(built, wall.Order);
        foreach (var closure in surplus.Recover(need.ResourceId, quantity, need.Cell, storage))
        {
            StockpileHandler.KeepOccupancy(editor, closure);
        }

        orders.Walls.Remove(wall.Id, built);
    }

    // Stone that had come from a cut goes back to what its order keeps before it is let go.
    private long Free(SegmentId built, WorkOrderId order)
    {
        if (orders.Segments.ReservationOf(built) is not { } reservation)
        {
            return 0;
        }

        CommittedEarth.Return(orders.Segments, reservation, storage, CommittedEarth.GroupOf(orders, order));
        orders.Segments.Reserve(built, default);
        CommittedEarth.ReleaseIfUnwanted(orders, order, storage, surplus.Materials);
        return reservation.Sources.Sum(source => source.Quantity);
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
        && segment.State == SegmentState.Pending
        && IsWorkToDo(segment)
        && orders.TryGetState(segment.Order, out var state)
        && (state is WorkOrderState.ConfirmedNotStarted or WorkOrderState.Started
            || (state == WorkOrderState.Closing && segment.IsClosing));

    private bool IsWorkToDo(in Segment segment) => segment.Task switch
    {
        SegmentTask.Cut or SegmentTask.Fill or SegmentTask.Wall => !WaitsForEmptying(segment),
        SegmentTask.Emptying => clearing is not null,
        SegmentTask.Demolition => WallDemolition.TryFindStanding(orders, segment.Id, out _, out _),
        _ => false,
    };

    // Neither a wall nor taking one down moves earth. A fill with its earth reserved lays it; without it, the material of the command.
    private List<TerrainEdit> EditsOf(in Segment segment, in ApplySegmentCommand command)
    {
        if (segment.Task is SegmentTask.Wall or SegmentTask.Demolition or SegmentTask.Emptying)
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
