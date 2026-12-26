using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// Applies <see cref="CancelRoadCommand"/>: each section of the road that is not built is cancelled, with its
/// terraforming order if that is not over. A built section, and what an order already did, stay;
/// what is left of the road, and the roads that meet it, make the banks they shared with what goes.
/// </summary>
public sealed class CancelRoadHandler(RoadNetwork network, IRoadWorkOrders orders) : ICommandHandler<CancelRoadCommand>
{
    public CommandResult Validate(in CancelRoadCommand command, in CommandContext context)
    {
        var sections = Cancellable(command.Road);

        return sections.Count > 0 && sections.All(CanGiveUpOrder)
            ? new CommandResult(true, ReasonCode.None)
            : new CommandResult(false, CancelRoadRejections.NotCancellable);
    }

    public long Apply(in CancelRoadCommand command, in CommandContext context)
    {
        var sections = Cancellable(command.Road);
        foreach (var id in sections)
        {
            if (network.WorkOrderOf(id) is { } order && orders.CanCancel(order))
            {
                orders.Cancel(order);
            }

            network.Transition(id, RoadSectionState.Cancelled);
        }

        RoadEliminations.MakeBanksAgain(network, orders, [.. sections.Select(network.Section)]);
        return 0;
    }

    private List<RoadSectionId> Cancellable(RoadId road) =>
    [
        .. network.SectionsOf(road).ToArray().Where(id => network.Section(id).Condition.State is
            RoadSectionState.ConfirmedNotStarted or RoadSectionState.UnderConstruction or RoadSectionState.Blocked),
    ];

    // An order that is over stays as it is; one that is neither over nor cancellable is blocked.
    private bool CanGiveUpOrder(RoadSectionId id) =>
        network.WorkOrderOf(id) is not { } order
        || orders.CanCancel(order)
        || (orders.TryGetState(order, out var state) && state is WorkOrderState.Finished or WorkOrderState.Cancelled);
}
