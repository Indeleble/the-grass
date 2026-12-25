using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Applies <see cref="CancelWorkOrderCommand"/>. What is not finished is given up and what it had
/// reserved goes back where it was; a finished wall stays, whatever is at its sides (rule 12).</summary>
/// <remarks>Material already on its way is the works' to deliver. A blocked order is cancelled by story 025.
/// </remarks>
public sealed class CancelWorkOrderHandler : ICommandHandler<CancelWorkOrderCommand>
{
    private readonly WorkOrders orders;
    private readonly IStorageSites storage;
    private readonly ExcavatedMaterials materials;
    private readonly TerraformingParameters parameters;
    private readonly ClosingBatters? batters;
    private readonly EarthReservations? reservations;
    private readonly ClearingOfStores? clearing;

    /// <summary>Without closings: what is not finished is given up and the order ends at once.</summary>
    public CancelWorkOrderHandler(
        WorkOrders orders, IStorageSites storage, ExcavatedMaterials materials, TerraformingParameters parameters)
    {
        this.orders = orders;
        this.storage = storage;
        this.materials = materials;
        this.parameters = parameters;
    }

    /// <summary>With closings: a started order closes the borders it leaves before it is cancelled.</summary>
    /// <param name="clearing">Empties the stockpiles the batters tread on; null if nothing does.</param>
    internal CancelWorkOrderHandler(
        WorkOrders orders, IStorageSites storage, EarthReservations reservations, ClosingBatters batters,
        ClearingOfStores? clearing = null)
        : this(orders, storage, reservations.Materials, reservations.Parameters)
    {
        this.reservations = reservations;
        this.batters = batters;
        this.clearing = clearing;
    }

    public CommandResult Validate(in CancelWorkOrderCommand command, in CommandContext context)
    {
        var isCancellable = CanCancel(command.Order);
        return new CommandResult(
            isCancellable, isCancellable ? ReasonCode.None : CancelWorkOrderRejections.NotCancellable);
    }

    public long Apply(in CancelWorkOrderCommand command, in CommandContext context)
    {
        // The batch is read first: it is forgotten as its orders end. Those already finished stay.
        foreach (var member in orders.BatchMatesOf(command.Order).Where(CanCancel))
        {
            Cancel(member);
        }

        return 0;
    }

    // Shared with the port of the roads, which cancels inside their own command.
    internal bool CanCancel(WorkOrderId order) =>
        orders.TryGetState(order, out var state)
        && state is WorkOrderState.ConfirmedNotStarted or WorkOrderState.Started;

    internal void Cancel(WorkOrderId order)
    {
        var group = CommittedEarth.GroupOf(orders, order);
        SegmentId[] segments = [.. orders.Segments.Of(order)];
        foreach (var id in segments.Where(IsUnfinished))
        {
            GiveUp(id, group);
        }

        // Only a started order goes through closing.
        if (orders.TryMove(order, WorkOrderState.Closing) && batters is not null)
        {
            Close(order);
        }

        orders.TryMove(order, WorkOrderState.Cancelled);
        CommittedEarth.ReleaseIfUnwanted(orders, parameters, order, storage, materials);
    }

    private bool IsUnfinished(SegmentId id) =>
        orders.Segments.TryGet(id, out var segment)
        && segment.State is not (SegmentState.Finished or SegmentState.Cancelled);

    private void GiveUp(SegmentId id, CommitGroupId group)
    {
        orders.TryMove(id, SegmentState.Cancelled);
        if (orders.Segments.ReservationOf(id) is { } reservation)
        {
            CommittedEarth.Return(orders.Segments, reservation, storage, group);
            orders.Segments.Reserve(id, default);
        }
    }

    // The borders between what is done and what is not are closed with batters, cuts first (rule 12). What was
    // reserved is already back, so the earth counted is what the fills can reserve now.
    private void Close(WorkOrderId order)
    {
        var closing = batters!;
        var kept = CellsOf(order, SegmentState.Finished);
        var unfinished = CellsOf(order, SegmentState.Cancelled);
        unfinished.ExceptWith(kept);

        // The order does not find its own footprint in the way of its batters.
        orders.SetFootprint(order, []);
        var earth = reservations!.AvailableEarthCm3(storage, CommittedEarth.Of(orders, order));
        var walls = new StandingWalls(closing.Terrain.Shape, StandingWalls.Finished(orders));
        var plan = closing.Plan(new ClosingRequest(kept, unfinished, walls, earth));
        foreach (var step in plan.OpenSteps)
        {
            orders.AddOpenStep(order, step);
        }

        CellIndex[] batterCells = [.. plan.Batters.SelectMany(batter => batter.Cells.Select(cell => cell.Cell))];
        orders.SetFootprint(order, kept.Concat(batterCells));

        // Before the batters, which wait for them (rule 5).
        var emptyings = AddEmptyings(order, batterCells, closing.Terrain);
        foreach (var batter in plan.Batters)
        {
            var fill = Order(order, batter);

            // With something still to be carried away, the earth a fill would reserve now may be named at a
            // stockpile that is about to go: the fills reserve afterwards, like those that wait for a closing cut.
            if (fill is { } id && emptyings == 0)
            {
                Reserve(order, id, closing.Terrain);
            }
        }
    }

    private int AddEmptyings(WorkOrderId order, CellIndex[] batterCells, ITerrainReader terrain)
    {
        var stores = clearing?.StoresOn(batterCells) ?? [];
        foreach (var store in stores)
        {
            LetGoOfWhatIsKeptAt(order, store.Site);
            orders.AddClosingSegment(
                order,
                new SegmentDefinition(
                    SegmentTask.Emptying,
                    default,
                    [.. store.Cells.Select(cell => new TargetCell(cell, terrain.Surface(cell)))]));
        }

        return stores.Count;
    }

    // What the cuts of the order keep names its site, and this one is going: it is carried away as free earth.
    private void LetGoOfWhatIsKeptAt(WorkOrderId order, SiteId site)
    {
        var group = CommittedEarth.GroupOf(orders, order);
        foreach (var kept in CommittedEarth.Of(orders, order).Where(kept => kept.Site == site))
        {
            storage.ReleaseCommitment(kept.Site, kept.Variant, group, kept.Quantity);
            orders.Segments.Keep(kept.Cut, orders.Segments.CommittedOf(kept.Cut).Remove(kept));
        }
    }

    private HashSet<CellIndex> CellsOf(WorkOrderId order, SegmentState state) =>
    [
        .. orders.Segments.Of(order).ToArray()
            .Where(id => orders.Segments.TryGet(id, out var segment) && segment.State == state)
            .SelectMany(id => orders.Segments.CellsOf(id).ToArray().Select(target => target.Cell)),
    ];

    // Returns the segment if it is a fill.
    private SegmentId? Order(WorkOrderId order, ClosingBatter batter)
    {
        var isFill = batter.Edge.Kind == SegmentKind.Fill;
        var quantities = isFill
            ? new SegmentQuantities { Fill = new Volume(batter.TakesCm3) }
            : new SegmentQuantities { SoilCut = new Volume(batter.GivesCm3) };
        var id = orders.AddClosingSegment(
            order,
            new SegmentDefinition(
                isFill ? SegmentTask.Fill : SegmentTask.Cut,
                SegmentWork.Of(parameters, quantities, plantRemovalWork: default),
                [.. batter.Cells.Select(cell => new TargetCell(cell.Cell, cell.Target))]));
        return isFill ? id : null;
    }

    // A fill that finds its earth now keeps it; one that needs the earth of the cuts of its closing is served
    // when they are done (story 016b-3).
    private void Reserve(WorkOrderId order, SegmentId fill, ITerrainReader terrain)
    {
        var left = ApplySegmentHandler.LeftToGo(terrain, orders.Segments.CellsOf(fill), isCut: false);
        var group = CommittedEarth.GroupOf(orders, order);
        if (reservations!.Reserve(left, storage, group, CommittedEarth.Of(orders, order)) is { } reservation)
        {
            orders.Segments.Reserve(fill, reservation);
            CommittedEarth.Take(orders.Segments, reservation);
        }
    }
}
