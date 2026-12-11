using System;
using System.IO;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Session;

/// <summary>
/// The status of the game, which changes only through the transitions of the specification. It has a summary if and
/// only if it is <see cref="GameStatus.Finished"/>.
/// </summary>
public sealed class GameStateMachine(GameStatePublisher? publisher = null) : ISavableState
{
    private readonly GameStatePublisher? _publisher = publisher;

    public GameStatus Status { get; private set; }

    public GameSummary? Summary { get; private set; }

    public string SystemId => "game.status";

    public int StateVersion => 1;

    /// <summary>
    /// Changes the status if the table has that transition; otherwise returns false and changes nothing. A game is
    /// finished with <see cref="TryFinish"/>, not here.
    /// </summary>
    public bool TryChangeTo(GameStatus next)
    {
        if (next == GameStatus.Finished || !IsTransition(Status, next))
        {
            return false;
        }

        Status = next;
        Summary = null;
        Publish();
        return true;
    }

    /// <summary>Finishes a game in progress and keeps its summary; false, changing nothing, in any other status.</summary>
    public bool TryFinish(GameSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);
        if (!IsTransition(Status, GameStatus.Finished))
        {
            return false;
        }

        Status = GameStatus.Finished;
        Summary = summary;
        Publish();
        return true;
    }

    public void WriteState(ICanonicalWriter writer) => Write(writer, Status, Summary);

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => new Snapshot(Status, Summary);

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        this.ThrowIfUnreadable(savedStateVersion, oldestReadable: 1);
        var status = (GameStatus)reader.ReadByte();
        if (!Enum.IsDefined(status))
        {
            throw new InvalidDataException($"System '{SystemId}' does not know status {(int)status}.");
        }

        var summary = reader.ReadBoolean() ? GameSummary.Read(reader) : null;
        if (summary is null == (status == GameStatus.Finished))
        {
            throw new InvalidDataException(
                $"System '{SystemId}' needs a summary for a finished game and only for it.");
        }

        Status = status;
        Summary = summary;
    }

    // What the view reads is derived from the status, and only a load that every system accepted gets here.
    public void RebuildDerived(ILoadContext context) => Publish();

    private void Publish() => _publisher?.Publish(Status, Summary);

    private static bool IsTransition(GameStatus from, GameStatus to) => from switch
    {
        GameStatus.NoGame => to is GameStatus.Creating,
        GameStatus.Creating => to is GameStatus.InProgress or GameStatus.NoGame,
        GameStatus.InProgress => to is GameStatus.Finished or GameStatus.NoGame,
        _ => to is GameStatus.Creating or GameStatus.NoGame,
    };

    private static void Write(ICanonicalWriter writer, GameStatus status, GameSummary? summary)
    {
        writer.Write((byte)status);
        writer.Write(summary is not null);
        summary?.Write(writer);
    }

    // The summary is immutable, so keeping the reference is a copy.
    private sealed class Snapshot(GameStatus status, GameSummary? summary) : ISaveSnapshot
    {
        public void WriteState(ICanonicalWriter writer) => Write(writer, status, summary);
    }
}
