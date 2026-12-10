using System;
using System.Collections.Generic;
using System.IO;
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

    // What is hashed and then the orders still queued in the inbox, which are saved but not hashed.
    internal void ExportState(ICanonicalWriter writer, CommandCodecs codecs)
    {
        WriteState(writer, codecs);
        _playerInbox.WriteQueued(codecs, writer);
    }

    // Everything is read and checked before anything changes: a load is never left half done. The step is between
    // two calls to ApplyPending and no mod has a call open.
    internal void ImportState(ICanonicalReader reader, CommandCodecs codecs)
    {
        SavedQueue saved;
        try
        {
            saved = ReadSaved(reader, codecs);
        }
        catch (Exception error) when (error is ArgumentException or KeyNotFoundException)
        {
            // A command its type refuses or an emitter this game does not list, such as an absent mod.
            throw new InvalidDataException($"The saved command queue cannot be loaded: {error.Message}", error);
        }

        Restore(saved);
    }

    private SavedQueue ReadSaved(ICanonicalReader reader, CommandCodecs codecs)
    {
        var playerSequence = reader.ReadInt64();
        Require(playerSequence >= 0, "the counter of the player is negative");

        var counters = new Dictionary<(CommandOrigin, EmitterId), SavedCounter>();
        ReadCounters(CommandOrigin.System, reader, counters);
        ReadCounters(CommandOrigin.Mod, reader, counters);
        var pending = ReadPending(reader, codecs, counters);
        return new SavedQueue(playerSequence, [.. counters.Values], pending, ReadQueued(reader, codecs));
    }

    private void ReadCounters(
        CommandOrigin origin,
        ICanonicalReader reader,
        Dictionary<(CommandOrigin, EmitterId), SavedCounter> counters)
    {
        var count = reader.ReadCount();
        string? previous = null;
        for (var index = 0; index < count; index++)
        {
            var textId = reader.ReadString();
            Require(previous is null || string.CompareOrdinal(previous, textId) < 0, "its counters are not in order");
            previous = textId;

            var emitter = EmitterOf(origin, textId);
            var lastSequence = reader.ReadInt64();
            Require(lastSequence > 0, $"the counter of '{textId}' is not positive");
            counters.Add((origin, emitter), new SavedCounter(origin, emitter, textId, lastSequence));
        }
    }

    private List<SavedCommand> ReadPending(
        ICanonicalReader reader,
        CommandCodecs codecs,
        Dictionary<(CommandOrigin, EmitterId), SavedCounter> counters)
    {
        var count = reader.ReadCount();

        // Without a capacity: a corrupt count must not reserve memory.
        var pending = new List<SavedCommand>();
        for (var index = 0; index < count; index++)
        {
            // The player is never pending between steps: its orders are sealed as they apply.
            var origin = (CommandOrigin)reader.ReadByte();
            Require(origin is CommandOrigin.System or CommandOrigin.Mod, "a pending command has a wrong origin");

            var emitter = EmitterOf(origin, reader.ReadString());
            var sequence = reader.ReadInt64();
            Require(
                counters.TryGetValue((origin, emitter), out var counter)
                    && sequence > 0 && sequence <= counter.LastSequence,
                "a pending sequence is not covered by the counter of its emitter");

            var command = codecs.Read(reader);
            var channel = ChannelOfSaved(command);
            var key = channel.SavedKey(this, new CommandTicket(origin, emitter, sequence), command);
            Require(pending.Count == 0 || pending[^1].Key.CompareTo(key) < 0, "its pending keys are not in order");
            pending.Add(new SavedCommand(key, channel, command));
        }

        return pending;
    }

    private List<PlayerOrder> ReadQueued(ICanonicalReader reader, CommandCodecs codecs)
    {
        var count = reader.ReadCount();
        var queued = new List<PlayerOrder>();
        for (var index = 0; index < count; index++)
        {
            var command = codecs.Read(reader);
            queued.Add(ChannelOfSaved(command).SavedOrder(_playerInbox, command));
        }

        return queued;
    }

    private void Restore(SavedQueue saved)
    {
        // Drops whatever was pending here.
        Seal();
        foreach (var (key, channel, command) in saved.Pending)
        {
            channel.Enqueue(this, new CommandTicket(key.Origin, key.Emitter, key.Sequence), command);
        }

        // After the pending commands, which have just moved the counters back to their own sequences.
        _lastSequences.Clear();
        _lastSequences[(CommandOrigin.Player, default)] = saved.PlayerSequence;
        foreach (var counter in saved.Counters)
        {
            _ = SinkOf(counter.Origin, counter.Emitter, counter.TextId);
            _lastSequences[(counter.Origin, counter.Emitter)] = counter.LastSequence;
        }

        // In any order: each sink only takes its own count.
        foreach (var (emitter, sink) in _sinks)
        {
            sink.RestoreCount(_lastSequences.GetValueOrDefault(emitter));
        }

        _playerInbox.Restore(saved.PlayerSequence, saved.Queued);
    }

    private EmitterId EmitterOf(CommandOrigin origin, string textId) =>
        origin == CommandOrigin.System ? _emitters.OfSystem(textId) : _emitters.OfMod(textId);

    private Channel ChannelOfSaved(object command) =>
        _channelsByType.TryGetValue(command.GetType(), out var channel)
            ? channel
            : throw new InvalidDataException($"No system handles the saved '{command.GetType().Name}'.");

    private static void Require(bool holds, string flaw)
    {
        if (!holds)
        {
            throw new InvalidDataException($"The saved command queue is corrupt: {flaw}.");
        }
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

    private sealed record SavedCounter(CommandOrigin Origin, EmitterId Emitter, string TextId, long LastSequence);

    private sealed record SavedCommand(CommandKey Key, Channel Channel, object Command);

    private sealed record SavedQueue(
        long PlayerSequence,
        List<SavedCounter> Counters,
        List<SavedCommand> Pending,
        List<PlayerOrder> Queued);
}
