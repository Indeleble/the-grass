using TheGrass.Simulation.Publication;

namespace TheGrass.Simulation.Session;

/// <summary>
/// The owner of the game state publishes through it on every change, with or without steps (ADR-0010 D11). It only
/// writes to the channel, so who reads it changes nothing in the game.
/// </summary>
public sealed class GameStatePublisher(GameStateChannel channel)
{
    public void Publish(GameStatus status, GameSummary? summary) =>
        channel.Publish(new GameStatePublication(status, summary));
}
