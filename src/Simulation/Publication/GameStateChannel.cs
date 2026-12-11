using System;
using System.Threading;

namespace TheGrass.Simulation.Publication;

/// <summary>
/// The one reference the owner of the game state replaces and the view reads, from whatever thread each is on. It does
/// not depend on the steps (ADR-0010 D11).
/// </summary>
public sealed class GameStateChannel
{
    private GameStatePublication _current = GameStatePublication.NoGame;

    public GameStatePublication Current => Volatile.Read(ref _current);

    public void Publish(GameStatePublication publication)
    {
        ArgumentNullException.ThrowIfNull(publication);
        Volatile.Write(ref _current, publication);
    }
}
