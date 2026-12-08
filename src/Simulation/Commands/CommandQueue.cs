using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace TheGrass.Simulation.Commands;

/// <summary>
/// The single queue of pending commands (ADR-0003 D3): whatever is sent waits for the next call to
/// <see cref="ApplyPending"/>, which applies it in the order of <see cref="CommandKey"/>. Commands are kept in
/// one reused buffer per type, so that they are never boxed. It is not thread-safe.
/// </summary>
[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "ADR-0003 D3.")]
public sealed class CommandQueue
{
    private readonly CommandTypeRegistry _types;
    private readonly EmitterTable _emitters;

    // Only looked up, never iterated.
    private readonly Dictionary<Type, Channel> _channelsByType = [];
    private readonly Dictionary<(CommandOrigin, EmitterId), CommandSink> _sinks = [];

    // In the order of registration; it only matters that every channel is sealed.
    private readonly List<Channel> _channels = [];

    private List<Entry> _pending = [];
    private List<Entry> _applying = [];
    private bool _isApplying;

    public CommandQueue(CommandTypeRegistry types, EmitterTable emitters)
    {
        _types = types;
        _emitters = emitters;
    }

    public ICommandOutcomes Outcomes => throw new NotImplementedException();

    public RejectionCounters Rejections => throw new NotImplementedException();

    /// <summary>
    /// Gives a registered command type its owner. Throws <see cref="KeyNotFoundException"/> on a type that is
    /// not registered and <see cref="InvalidOperationException"/> on a second handler.
    /// </summary>
    public void RegisterHandler<TCommand>(ICommandHandler<TCommand> handler)
        where TCommand : struct
    {
        var declaration = _types.Get(typeof(TCommand)).Declaration;
        var channel = new Channel<TCommand>(handler);
        if (!_channelsByType.TryAdd(typeof(TCommand), channel))
        {
            throw new InvalidOperationException($"Command '{declaration.TextId}' already has a handler.");
        }

        _channels.Add(channel);
    }

    /// <summary>The sink of a system, always the same one, so that it has a single counter.</summary>
    public ICommandSink SinkForSystem(string textId) => SinkOf(CommandOrigin.System, _emitters.OfSystem(textId));

    /// <summary>The sink of a mod, always the same one, so that it has a single counter.</summary>
    public ICommandSink SinkForMod(string textId) => SinkOf(CommandOrigin.Mod, _emitters.OfMod(textId));

    /// <summary>
    /// Applies, as phase 1 of <paramref name="step"/>, everything sent since the previous call. What a handler
    /// sends meanwhile waits for the next one. A handler that throws is a defect that leaves the queue unusable.
    /// </summary>
    public void ApplyPending(long step)
    {
        if (_isApplying)
        {
            throw new InvalidOperationException("A command cannot be applied from within another one.");
        }

        _isApplying = true;
        Seal();
        _applying.Sort();
        foreach (var entry in _applying)
        {
            // The step is only known now: a pending command applies in whichever step comes next.
            var context = new CommandContext(entry.Key with { Step = step });
            entry.Channel.Apply(entry.Slot, in context);
        }

        _isApplying = false;
    }

    internal void Enqueue<TCommand>(CommandTicket ticket, in TCommand command)
        where TCommand : struct
    {
        var declaration = _types.CheckShape(ticket.Origin, in command).Declaration;
        if (!_channelsByType.TryGetValue(typeof(TCommand), out var channel))
        {
            throw new InvalidOperationException($"Command '{declaration.TextId}' has no handler.");
        }

        var slot = ((Channel<TCommand>)channel).Add(in command);
        var key = new CommandKey(0, declaration.Stage, 0, ticket.Origin, ticket.Emitter, ticket.Sequence);
        _pending.Add(new Entry(key, channel, slot));
    }

    private CommandSink SinkOf(CommandOrigin origin, EmitterId emitter)
    {
        if (!_sinks.TryGetValue((origin, emitter), out var sink))
        {
            sink = new CommandSink(this, origin, emitter);
            _sinks.Add((origin, emitter), sink);
        }

        return sink;
    }

    // Swaps the buffers, so that what is sent from now on does not mix with what is about to apply.
    private void Seal()
    {
        (_pending, _applying) = (_applying, _pending);
        _pending.Clear();
        foreach (var channel in _channels)
        {
            channel.Seal();
        }
    }

    // One element of the ordered index of keys; the command itself stays in the buffer of its type.
    private readonly record struct Entry(CommandKey Key, Channel Channel, int Slot) : IComparable<Entry>
    {
        public int CompareTo(Entry other) => Key.CompareTo(other.Key);
    }

    private abstract class Channel
    {
        public abstract void Seal();

        public abstract void Apply(int slot, in CommandContext context);
    }

    private sealed class Channel<TCommand>(ICommandHandler<TCommand> handler) : Channel
        where TCommand : struct
    {
        private List<TCommand> _pending = [];
        private List<TCommand> _applying = [];

        public int Add(in TCommand command)
        {
            _pending.Add(command);
            return _pending.Count - 1;
        }

        public override void Seal()
        {
            (_pending, _applying) = (_applying, _pending);
            _pending.Clear();
        }

        public override void Apply(int slot, in CommandContext context)
        {
            // By reference to avoid a copy; safe because nothing is added to this buffer while it applies.
            ref readonly var command = ref CollectionsMarshal.AsSpan(_applying)[slot];
            if (handler.Validate(in command, in context).IsValid)
            {
                handler.Apply(in command, in context);
            }
        }
    }
}
