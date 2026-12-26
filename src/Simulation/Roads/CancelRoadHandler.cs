using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// Applies <see cref="CancelRoadCommand"/>: each section of the road that is not built is cancelled, with its
/// terraforming order if that is not over. A built section, and what an order already did, stay;
/// what is left of the road, and the roads that meet it, are laid without what goes.
/// </summary>
public sealed class CancelRoadHandler(
    RoadNetwork network, IRoadWorkOrders orders, ITerrainReader terrain, IRoadRulesReader rules)
    : ICommandHandler<CancelRoadCommand>
{
    public CommandResult Validate(in CancelRoadCommand command, in CommandContext context)
    {
        var sections = Cancellable(command.Road);

        return sections.Count > 0 && sections.All(id => RoadEliminations.CanGiveUpOrder(network, orders, id))
            ? new CommandResult(true, ReasonCode.None)
            : new CommandResult(false, CancelRoadRejections.NotCancellable);
    }

    public long Apply(in CancelRoadCommand command, in CommandContext context)
    {
        var sections = Cancellable(command.Road);
        var again = new RoadSectionsAgain(network, orders, terrain, rules);
        var leaving = again.Leaving([.. sections.Select(network.Section)]);
        foreach (var id in sections)
        {
            if (network.WorkOrderOf(id) is { } order && orders.CanCancel(order))
            {
                orders.Cancel(order);
            }

            network.Transition(id, RoadSectionState.Cancelled);
        }

        again.LayNeighbours(orders, leaving);
        return 0;
    }

    private List<RoadSectionId> Cancellable(RoadId road) =>
    [
        .. network.SectionsOf(road).ToArray().Where(id => network.Section(id).Condition.State is
            RoadSectionState.ConfirmedNotStarted or RoadSectionState.UnderConstruction or RoadSectionState.Blocked),
    ];
}
