using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>Applies <see cref="DeleteSegmentsCommand"/>: every section of the list, or none. Those that shared banks or a
/// junction with them are laid without them, once.</summary>
public sealed class DeleteSegmentsHandler(
    RoadNetwork network, IRoadWorkOrders orders, ITerrainReader terrain, IRoadRulesReader rules)
    : ICommandHandler<DeleteSegmentsCommand>
{
    public CommandResult Validate(in DeleteSegmentsCommand command, in CommandContext context)
    {
        if (!command.Sections.All(network.HasLiveSection))
        {
            return new(false, EditRoadRejections.NoSuchTarget);
        }

        return command.Sections.All(id => RoadEliminations.CanEnd(network, orders, rules, id))
            ? new(true, ReasonCode.None)
            : new(false, EditRoadRejections.NotEditable);
    }

    public long Apply(in DeleteSegmentsCommand command, in CommandContext context)
    {
        RoadEliminations.EndAll(network, orders, new(network, orders, terrain, rules), command.Sections);
        return 0;
    }
}
