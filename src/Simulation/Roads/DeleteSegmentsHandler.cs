using System.Collections.Generic;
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
        new SectionRemoval(network, terrain, rules).EndAll(orders, command.Sections);
        return 0;
    }
}

/// <summary>How the sections of a command leave the network, for every command that ends any: together, and what stays is
/// put right once.</summary>
internal sealed class SectionRemoval(RoadNetwork network, ITerrainReader terrain, IRoadRulesReader rules)
{
    /// <summary>Ends the sections, merges what is left at their nodes and lays once those that shared banks or a junction
    /// with them. Only after <see cref="RoadEliminations.CanEnd"/> accepts every one.</summary>
    /// <param name="orders">The write access of the handler, which only gives it for this.</param>
    public void EndAll(IRoadWorkOrders orders, IReadOnlyList<RoadSectionId> ids)
    {
        var again = new RoadSectionsAgain(network, orders, terrain, rules);

        // With the works that were replacing them, which end too, whether they are among the sections or not.
        var ending = ids.SelectMany(id => new[] { id, network.ReplacementOf(id) }.OfType<RoadSectionId>())
            .Distinct()
            .Select(network.Section)
            .ToList();
        var leaving = again.Leaving(ending);
        var replaced = network.SectionIds.Where(id => network.ReplacementOf(id) is not null)
            .ToLookup(id => network.ReplacementOf(id)!.Value);
        foreach (var id in ids)
        {
            // Ending one may already have ended another: the works that were replacing it.
            if (network.HasLiveSection(id))
            {
                RoadEliminations.End(network, orders, id);
            }
        }

        // Works that give back what they were replacing leave the network as it was before them, with its nodes. Before the
        // neighbours are laid, for they are laid beside the merged road.
        new NodeMerge(network, rules).MergeAt(ending
            .Where(section => !replaced[section.Id].Any(network.HasLiveSection))
            .SelectMany(section => new[] { section.Start, section.End }));
        again.LayNeighbours(orders, leaving);
    }
}
