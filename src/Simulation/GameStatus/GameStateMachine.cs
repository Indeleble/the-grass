using System;
using System.IO;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Session;

/// <summary>The status of the game, which changes only through the transitions of the specification.</summary>
public sealed class GameStateMachine : ISavableState
{
    public GameStatus Status { get; private set; }

    public GameSummary? Summary => throw new NotImplementedException();

    public bool TryFinish(GameSummary summary) => throw new NotImplementedException();

    public string SystemId => "game.status";

    public int StateVersion => 1;

    /// <summary>Changes the status if the table has that transition; otherwise returns false and changes nothing.</summary>
    public bool TryChangeTo(GameStatus next)
    {
        if (!IsTransition(Status, next))
        {
            return false;
        }

        Status = next;
        return true;
    }

    public void WriteState(ICanonicalWriter writer) => Write(writer, Status);

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => new Snapshot(Status);

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        this.ThrowIfUnreadable(savedStateVersion, oldestReadable: 1);
        var saved = (GameStatus)reader.ReadByte();
        if (!Enum.IsDefined(saved))
        {
            throw new InvalidDataException($"System '{SystemId}' does not know status {(int)saved}.");
        }

        Status = saved;
    }

    // Nothing is derived from the status.
    public void RebuildDerived(ILoadContext context)
    {
    }

    private static bool IsTransition(GameStatus from, GameStatus to) => from switch
    {
        GameStatus.NoGame => to is GameStatus.Creating,
        GameStatus.Creating => to is GameStatus.InProgress or GameStatus.NoGame,
        GameStatus.InProgress => to is GameStatus.Finished or GameStatus.NoGame,
        _ => to is GameStatus.Creating or GameStatus.NoGame,
    };

    private static void Write(ICanonicalWriter writer, GameStatus status) => writer.Write((byte)status);

    private sealed class Snapshot(GameStatus status) : ISaveSnapshot
    {
        public void WriteState(ICanonicalWriter writer) => Write(writer, status);
    }
}
