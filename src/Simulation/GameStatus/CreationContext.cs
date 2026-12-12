using System.Collections.Generic;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Session;

/// <summary>
/// What the steps of one creation see. It stands between them and the queue, to keep the outcomes of their commands
/// through the later rounds, which the queue does not.
/// </summary>
internal sealed class CreationContext(CreationRequest request) : ICreationContext, ICommandSink, ICommandOutcomes
{
    private readonly List<CommandTicket> _unread = [];

    // Only looked up, never iterated.
    private readonly Dictionary<CommandTicket, CommandOutcome> _outcomes = [];

    private ICreationWorld? _world;
    private ICommandSink? _sink;

    public CreationRequest Request { get; } = request;

    public ICommandSink Commands => this;

    public ICommandOutcomes Outcomes => this;

    /// <summary>True once a command was rejected, ran in a loop or had no world: it does not go back.</summary>
    public bool HasFailed { get; private set; }

    public void Attach(ICreationWorld world)
    {
        _world = world;
        _sink = world.Commands.SinkForSystem(SessionCommands.CreationEmitter);
    }

    public CommandTicket Emit<TCommand>(in TCommand command)
        where TCommand : struct
    {
        if (_sink is null)
        {
            HasFailed = true;
            return default;
        }

        var ticket = _sink.Emit(in command);
        _unread.Add(ticket);
        return ticket;
    }

    public bool TryGet(CommandTicket ticket, out CommandOutcome outcome) => _outcomes.TryGetValue(ticket, out outcome);

    public bool ApplyPendingCommands()
    {
        HasFailed = HasFailed
            || _world is null
            || !PendingCommandApplier.Apply(_world.Commands, _world.StepCount, KeepOutcomes);
        return !HasFailed;
    }

    private void KeepOutcomes() => _unread.RemoveAll(ticket =>
    {
        var applied = _world!.Commands.Outcomes.TryGet(ticket, out var outcome);
        if (applied)
        {
            _outcomes.Add(ticket, outcome);
        }

        return applied;
    });
}
