using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Resources;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Applies <see cref="CancelWorkOrderCommand"/>. What is not finished is given up and what it had
/// reserved goes back where it was; a finished wall stays, whatever is at its sides (rule 12).</summary>
/// <remarks>Material already on its way is the works' to deliver. A blocked order is cancelled by story 025.
/// </remarks>
public sealed class CancelWorkOrderHandler(
    WorkOrders orders, IStorageSites storage, ExcavatedMaterials materials)
    : ICommandHandler<CancelWorkOrderCommand>
{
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

        // Only a started order goes through closing, where it has nothing to close yet (story 016).
        orders.TryMove(order, WorkOrderState.Closing);
        orders.TryMove(order, WorkOrderState.Cancelled);
        CommittedEarth.ReleaseIfUnwanted(orders, order, storage, materials);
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
}
