using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.InteropServices;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Commands;

/// <summary>
/// The single queue of pending commands (ADR-0003 D3): whatever is sent waits for the next call to
/// <see cref="ApplyPending"/>, which applies it in the order of <see cref="CommandKey"/>. Commands are kept in
/// one reused buffer per type, so that they are never boxed. It is not thread-safe.
/// </summary>
[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "ADR-0003 D3.")]
public sealed partial class CommandQueue
{
    private readonly CommandTypeRegistry _types;
    private readonly EmitterTable _emitters;
    private readonly CommandOutcomes _outcomes = new();
    private readonly PlayerCommandInbox _playerInbox;

    // Only looked up, never iterated, but for restoring the count of every sink, where the order does not matter.
    private readonly Dictionary<Type, Channel> _channelsByType = [];
    private readonly Dictionary<(CommandOrigin, EmitterId), CommandSink> _sinks = [];

    // In the order of registration; it only matters that every channel is sealed.
    private readonly List<Channel> _channels = [];

    // The last sequence queued by each emitter, which between steps is the count of its sink or of the inbox. Both
    // are state; they are only iterated in the order of the emitters.
    private readonly Dictionary<(CommandOrigin Origin, EmitterId Emitter), long> _lastSequences = [];

    // The player is not listed: it has no text id.
    private readonly Dictionary<(CommandOrigin, EmitterId), string> _textIds = new()
    {
        [(CommandOrigin.Player, default)] = string.Empty,
    };

    // The chained trips that had a rejection in the phase 1 under way. Only looked up, never iterated.
    private readonly HashSet<(CommandOrigin, EmitterId, TripId)> _brokenTrips = [];

    private List<Entry> _pending = [];
    private List<Entry> _applying = [];
    private bool _isApplying;
    private Exception? _failure;

    public CommandQueue(CommandTypeRegistry types, EmitterTable emitters)
    {
        _types = types;
        _emitters = emitters;
        _playerInbox = new PlayerCommandInbox(this);
    }

    /// <summary>What the commands of the last <see cref="ApplyPending"/> gave.</summary>
    public ICommandOutcomes Outcomes => _outcomes;

    public RejectionCounters Rejections { get; } = new();

    /// <summary>What <see cref="Outcomes"/> holds, in the order of application.</summary>
    internal ReadOnlySpan<CommandOutcome> AppliedOutcomes => _outcomes.InOrder;

    /// <summary>True if something sent waits for the next <see cref="ApplyPending"/>.</summary>
    internal bool HasPending => _pending.Count > 0;

    /// <summary>
    /// Told of every order of the player twice: before its owner is asked, with <see cref="OrderResult.Unknown"/>, and again with what
    /// it gave. So what is written somewhere else holds also the order that broke or hung the game.
    /// </summary>
    internal Action<LoggedOrder>? OrderRecorder { get; set; }

    /// <summary>The player's orders, with what each one gave.</summary>
    public OrderLog OrderLog { get; } = new();

    /// <summary>What the presentation is given: it never touches the queue itself.</summary>
    public IPlayerCommandInbox PlayerInbox => _playerInbox;

    /// <summary>
    /// Gives a registered command type its owner. Throws <see cref="KeyNotFoundException"/> on a type that is
    /// not registered and <see cref="InvalidOperationException"/> on a second handler.
    /// </summary>
    public void RegisterHandler<TCommand>(ICommandHandler<TCommand> handler)
        where TCommand : struct
    {
        var declaration = _types.Get(typeof(TCommand)).Declaration;
        var channel = new Channel<TCommand>(declaration.TextId, handler);
        if (!_channelsByType.TryAdd(typeof(TCommand), channel))
        {
            throw new InvalidOperationException($"Command '{declaration.TextId}' already has a handler.");
        }

        _channels.Add(channel);
    }

    /// <summary>
    /// Ends the mounting: throws <see cref="InvalidOperationException"/>, naming them, if registered types have no
    /// handler, which otherwise would only show when one of them is sent.
    /// </summary>
    internal void RequireHandlers()
    {
        var missing = _types.Registrations.Where(command => !_channelsByType.ContainsKey(command.CommandType))
            .Select(command => $"'{command.Declaration.TextId}'")
            .ToArray();
        if (missing.Length > 0)
        {
            throw new InvalidOperationException($"Commands without a handler: {string.Join(", ", missing)}.");
        }
    }

    /// <summary>The sink of a system, always the same one, so that it has a single counter.</summary>
    public ICommandSink SinkForSystem(string textId) =>
        SinkOf(CommandOrigin.System, _emitters.OfSystem(textId), textId);

    /// <summary>The sink of a mod, always the same one, so that it has a single counter.</summary>
    public ICommandSink SinkForMod(string textId) => SinkOf(CommandOrigin.Mod, _emitters.OfMod(textId), textId);

    /// <summary>
    /// Applies, as phase 1 of <paramref name="step"/>, everything sent since the previous call, after sealing
    /// what the player's inbox holds. What a handler sends meanwhile waits for the next one. A handler that
    /// throws is a defect that leaves the queue unusable: every later call throws, with that failure as its cause.
    /// </summary>
    public void ApplyPending(long step)
    {
        RequireUsable();
        _playerInbox.SealQueued();
        ApplySent(step);
    }

    /// <summary>
    /// As <see cref="ApplyPending"/>, but with no step under way: what the player's inbox holds waits for the first
    /// one, as an order always applies in a step (ADR-0003 D8). For <see cref="PendingCommandApplier"/> alone.
    /// </summary>
    internal void ApplyWithoutAStep(long completedSteps)
    {
        RequireUsable();
        ApplySent(completedSteps);
    }

    // Reads only what is fixed before the first step, so any thread may call it.
    internal void CheckSendable<TCommand>(CommandOrigin origin, in TCommand command)
        where TCommand : struct => Route(origin, in command);

    // A system or a mod numbers its command as it sends it, so its ticket and its key agree.
    internal void Enqueue<TCommand>(CommandTicket ticket, in TCommand command)
        where TCommand : struct => Enqueue(ticket, ticket.Sequence, in command);

    internal void Enqueue<TCommand>(CommandTicket ticket, long sequence, in TCommand command)
        where TCommand : struct
    {
        var (declaration, channel) = Route(ticket.Origin, in command);
        var slot = channel.Add(in command);
        var (key, trip) = KeyOf(declaration, ticket with { Sequence = sequence }, in command);
        _pending.Add(new Entry(key, ticket, channel, slot, trip));
        _lastSequences[(ticket.Origin, ticket.Emitter)] = sequence;
    }

    private void RequireUsable()
    {
        if (_failure is not null)
        {
            throw new InvalidOperationException("A command broke as it applied: the queue cannot go on.", _failure);
        }

        if (_isApplying)
        {
            throw new InvalidOperationException("A command cannot be applied from within another one.");
        }
    }

    private void ApplySent(long step)
    {
        _isApplying = true;
        try
        {
            ApplySealed(step);
        }
        catch (Exception failure)
        {
            _failure = failure;
            throw;
        }

        _isApplying = false;
    }

    private void ApplySealed(long step)
    {
        Seal();
        _outcomes.Clear();
        _brokenTrips.Clear();
        _applying.Sort();
        foreach (var entry in _applying)
        {
            Apply(in entry, step);
        }
    }

    // The key of a command that has not applied yet: its step is not known, so it is 0.
    private static (CommandKey Key, TripId Trip) KeyOf<TCommand>(
        CommandDeclaration declaration, CommandTicket numbered, in TCommand command)
        where TCommand : struct
    {
        var (instantMs, trip) = CommandTiming<TCommand>.Read?.Invoke(in command) ?? default;
        var key = new CommandKey(
            0, declaration.Stage, instantMs, numbered.Origin, numbered.Emitter, numbered.Sequence);
        return (key, trip);
    }

    private void Apply(in Entry entry, long step)
    {
        // The step is only known now: a pending command applies in whichever step comes next.
        var key = entry.Key with { Step = step };
        var trip = (entry.Ticket.Origin, entry.Ticket.Emitter, entry.Trip);
        if (key.Origin == CommandOrigin.Player)
        {
            // What it gives will never be known if its owner throws or does not come back.
            OrderRecorder?.Invoke(entry.Channel.Logged(entry.Slot, in key, OrderResult.Unknown));
        }

        var outcome = _brokenTrips.Contains(trip) ? Discard(entry.Ticket) : AskOwner(in entry, new CommandContext(key));
        if (!outcome.Applied && entry.Trip != TripId.None)
        {
            _brokenTrips.Add(trip);
        }

        // Only what comes from outside the simulation is logged (ADR-0003 D5).
        if (key.Origin == CommandOrigin.Player)
        {
            var result = new OrderResult(outcome.Applied, outcome.Reason, outcome.ResultValue);
            var order = entry.Channel.Logged(entry.Slot, in key, result);
            OrderLog.Add(order);
            OrderRecorder?.Invoke(order);
        }
    }

    // What a broken trip had left is discarded without asking its owner, and is not counted as a rejection of its
    // own: the diagnostic is the one transfer that broke the trip (ADR-0003 D4).
    private CommandOutcome Discard(CommandTicket ticket)
    {
        var outcome = new CommandOutcome(ticket, false, RejectionReasons.TripDiscarded, 0);
        _outcomes.Add(in outcome);
        return outcome;
    }

    private CommandOutcome AskOwner(in Entry entry, in CommandContext context)
    {
        var outcome = entry.Channel.Apply(entry.Slot, entry.Ticket, in context);
        Report(entry.Channel, in outcome);
        return outcome;
    }

    private (CommandDeclaration Declaration, Channel<TCommand> Channel) Route<TCommand>(
        CommandOrigin origin, in TCommand command)
        where TCommand : struct
    {
        var declaration = _types.CheckShape(origin, in command).Declaration;
        return _channelsByType.TryGetValue(typeof(TCommand), out var channel)
            ? (declaration, (Channel<TCommand>)channel)
            : throw new InvalidOperationException($"Command '{declaration.TextId}' has no handler.");
    }

    private void Report(Channel channel, in CommandOutcome outcome)
    {
        _outcomes.Add(in outcome);
        if (!outcome.Applied)
        {
            Rejections.Record(channel.CommandTextId, outcome.Ticket);
        }
    }

    private CommandSink SinkOf(CommandOrigin origin, EmitterId emitter, string textId)
    {
        if (!_sinks.TryGetValue((origin, emitter), out var sink))
        {
            sink = new CommandSink(this, origin, emitter);
            _sinks.Add((origin, emitter), sink);
            _textIds.Add((origin, emitter), textId);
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
    private readonly record struct Entry(
        CommandKey Key, CommandTicket Ticket, Channel Channel, int Slot, TripId Trip)
        : IComparable<Entry>
    {
        public int CompareTo(Entry other) => Key.CompareTo(other.Key);
    }

    private abstract class Channel(string commandTextId)
    {
        public string CommandTextId { get; } = commandTextId;

        public abstract Type CommandType { get; }

        // Of a command not sealed yet.
        public abstract void WritePending(int slot, CommandCodecs codecs, ICanonicalWriter writer);

        public abstract void Seal();

        public abstract CommandOutcome Apply(int slot, CommandTicket ticket, in CommandContext context);

        // Asked of the channel because only it knows the type of the command.
        public abstract LoggedOrder Logged(int slot, in CommandKey key, OrderResult result);

        // The three of a load, where the command comes boxed. The first two check that it can be sent.
        public abstract CommandKey SavedKey(CommandQueue queue, CommandTicket numbered, object command);

        public abstract PlayerOrder SavedOrder(PlayerCommandInbox inbox, object command);

        public abstract void Enqueue(CommandQueue queue, CommandTicket ticket, object command);
    }

    private sealed class Channel<TCommand>(string commandTextId, ICommandHandler<TCommand> handler)
        : Channel(commandTextId)
        where TCommand : struct
    {
        private List<TCommand> _pending = [];
        private List<TCommand> _applying = [];

        public override Type CommandType => typeof(TCommand);

        public override CommandKey SavedKey(CommandQueue queue, CommandTicket numbered, object command)
        {
            var typed = (TCommand)command;
            var (declaration, _) = queue.Route(numbered.Origin, in typed);
            return KeyOf(declaration, numbered, in typed).Key;
        }

        public override PlayerOrder SavedOrder(PlayerCommandInbox inbox, object command) =>
            inbox.Prepare((TCommand)command);

        public override void Enqueue(CommandQueue queue, CommandTicket ticket, object command) =>
            queue.Enqueue(ticket, (TCommand)command);

        public override void WritePending(int slot, CommandCodecs codecs, ICanonicalWriter writer) =>
            codecs.Write(in CollectionsMarshal.AsSpan(_pending)[slot], writer);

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

        public override LoggedOrder Logged(int slot, in CommandKey key, OrderResult result) =>
            new LoggedOrder<TCommand>(key.Step, key.Sequence, _applying[slot], result);

        public override CommandOutcome Apply(int slot, CommandTicket ticket, in CommandContext context)
        {
            // By reference to avoid a copy; safe because nothing is added to this buffer while it applies.
            ref readonly var command = ref CollectionsMarshal.AsSpan(_applying)[slot];
            var result = handler.Validate(in command, in context);
            return result.IsValid
                ? new CommandOutcome(ticket, true, ReasonCode.None, handler.Apply(in command, in context))
                : new CommandOutcome(ticket, false, result.Reason, 0);
        }
    }
}
