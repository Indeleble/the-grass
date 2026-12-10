using System;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Commands;

/// <summary>
/// What the command queue holds that affects the future (ADR-0003, TR-tiempo-014): the sequence counter of every
/// emitter and the pending commands with their keys. The orders still queued in the player's inbox are not part of
/// it, because they arrive from outside at any moment of real time. It is read between steps.
/// </summary>
public sealed class CommandQueueState(CommandQueue queue, CommandCodecs codecs) : ISavableState
{
    public string SystemId => "commands";

    public int StateVersion => 1;

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> if a command type that can be sent has no codec.
    /// </summary>
    public void WriteState(ICanonicalWriter writer) => queue.WriteState(writer, codecs);

    public void ExportState(ICanonicalWriter writer) => throw new NotImplementedException();

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => throw new NotImplementedException();

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context) =>
        throw new NotImplementedException();

    public void RebuildDerived(ILoadContext context) => throw new NotImplementedException();
}
