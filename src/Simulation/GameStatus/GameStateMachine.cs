using System;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Session;

/// <summary>The status of the game, which changes only through the transitions of the specification.</summary>
public sealed class GameStateMachine : ISavableState
{
    public GameStatus Status => throw new NotImplementedException();

    public string SystemId => throw new NotImplementedException();

    public int StateVersion => throw new NotImplementedException();

    public bool TryChangeTo(GameStatus next) => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => throw new NotImplementedException();

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context) =>
        throw new NotImplementedException();

    public void RebuildDerived(ILoadContext context) => throw new NotImplementedException();
}
