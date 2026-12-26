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
        var again = new RoadSectionsAgain(network, orders, terrain, rules);

        // With the works that were replacing them, which end too, in the list or not.
        var leaving = again.Leaving(
        [
            .. command.Sections
                .SelectMany(id => new[] { id, network.ReplacementOf(id) }.OfType<RoadSectionId>())
                .Distinct()
                .Select(network.Section),
        ]);
        foreach (var id in command.Sections)
        {
            // Ending one may already have ended another: the works that were replacing it.
            if (network.HasLiveSection(id))
            {
                RoadEliminations.End(network, orders, id);
            }
        }

        again.LayNeighbours(orders, leaving);
        return 0;
    }
}
