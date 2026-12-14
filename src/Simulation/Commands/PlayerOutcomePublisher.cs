using TheGrass.Simulation.Publication;

namespace TheGrass.Simulation.Commands;

/// <summary>
/// Publishes what the player's orders of the step gave, in the order they applied (ADR-0003 D5), so that the view,
/// which lives on another thread, learns it from a publication. Those of systems and mods stay inside.
/// </summary>
internal sealed class PlayerOutcomePublisher(CommandQueue queue) : IStatePublisher
{
    public string PublisherId => "commands.player_outcomes";

    public void Publish(in PublishContext context, PublicationWriter writer)
    {
        foreach (var outcome in queue.AppliedOutcomes)
        {
            if (outcome.Ticket.Origin == CommandOrigin.Player)
            {
                writer.AddEvent(in outcome);
            }
        }
    }
}
