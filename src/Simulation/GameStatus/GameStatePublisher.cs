using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Simulation.Session;

public sealed class GameStatePublisher(GameStateChannel channel)
{
    public void Publish(GameStatus status, GameSummary? summary) => throw new NotImplementedException(channel.ToString());
}
