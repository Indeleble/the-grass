using System;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Commands;

/// <summary>
/// What the command queue holds that affects the future (ADR-0003, TR-tiempo-014): the sequence counter of every
/// emitter and the pending commands with their keys. The orders still queued in the player's inbox are saved but
/// not hashed, because they arrive from outside at any moment of real time. It is read between steps.
/// </summary>
public sealed class CommandQueueState(CommandQueue queue, CommandCodecs codecs) : ISavableState
{
    public string SystemId => "commands";

    public int StateVersion => 1;

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> if a command type that can be sent has no codec.
    /// </summary>
    public void WriteState(ICanonicalWriter writer) => queue.WriteState(writer, codecs);

    public void ExportState(ICanonicalWriter writer) => queue.ExportState(writer, codecs);

    // The queue holds a handful of commands, so the copy is its bytes.
    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) =>
        new Snapshot(Copy(WriteState, arena), Copy(ExportState, arena));

    /// <summary>
    /// Replaces counters, pending commands and queued orders, which get new tickets. On data it cannot load,
    /// among them the commands of a mod this game does not have, throws <see cref="System.IO.InvalidDataException"/>
    /// and changes nothing.
    /// </summary>
    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        this.ThrowIfUnreadable(savedStateVersion, oldestReadable: 1);
        queue.ImportState(reader, codecs);
    }

    // Nothing is derived from the queue.
    public void RebuildDerived(ILoadContext context)
    {
    }

    private static ReadOnlyMemory<byte> Copy(Action<ICanonicalWriter> write, ISnapshotArena arena)
    {
        var writer = new CanonicalWriter();
        write(writer);
        return arena.Copy<byte>(writer.WrittenBytes);
    }

    private sealed class Snapshot(ReadOnlyMemory<byte> hashed, ReadOnlyMemory<byte> exported) : ISaveSnapshot
    {
        public void WriteState(ICanonicalWriter writer) => writer.Write(hashed.Span);

        public void ExportState(ICanonicalWriter writer) => writer.Write(exported.Span);
    }
}
