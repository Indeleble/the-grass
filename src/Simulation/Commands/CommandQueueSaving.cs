using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Commands;

public sealed partial class CommandQueue
{
    // Emitters are named by their text id and never by their index, which moves when a mod is added or removed
    // (TD-158). The step of a pending command is not known yet, so it is not written (TD-172); its stage and
    // instant follow from the command itself.
    internal void WriteState(ICanonicalWriter writer, CommandCodecs codecs)
    {
        RequireCodecs(codecs);
        writer.Write(_lastSequences.GetValueOrDefault((CommandOrigin.Player, default)));
        WriteCounters(CommandOrigin.System, writer);
        WriteCounters(CommandOrigin.Mod, writer);
        WritePending(writer, codecs);
    }

    // Every type with a handler, pending or not, so that a missing codec shows the first time and not by chance.
    private void RequireCodecs(CommandCodecs codecs)
    {
        var bare = _channels.Find(channel => !codecs.Covers(channel.CommandType));
        if (bare is not null)
        {
            throw new InvalidOperationException($"Command '{bare.CommandTextId}' has no codec.");
        }
    }

    // The index of an emitter follows the ordinal order of its text id.
    private void WriteCounters(CommandOrigin origin, ICanonicalWriter writer)
    {
        var counters = _lastSequences
            .Where(counter => counter.Key.Origin == origin)
            .OrderBy(counter => counter.Key.Emitter.OrderIndex)
            .ToArray();

        writer.WriteCount(counters.Length);
        foreach (var (emitter, lastSequence) in counters)
        {
            writer.Write(_textIds[emitter]);
            writer.Write(lastSequence);
        }
    }

    private void WritePending(ICanonicalWriter writer, CommandCodecs codecs)
    {
        var pending = _pending.ToArray();
        Array.Sort(pending);

        writer.WriteCount(pending.Length);
        foreach (var entry in pending)
        {
            writer.Write((byte)entry.Key.Origin);
            writer.Write(_textIds[(entry.Key.Origin, entry.Key.Emitter)]);
            writer.Write(entry.Key.Sequence);
            entry.Channel.WritePending(entry.Slot, codecs, writer);
        }
    }
}
