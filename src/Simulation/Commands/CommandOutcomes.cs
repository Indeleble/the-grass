using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace TheGrass.Simulation.Commands;

/// <summary>What applying one command gave (ADR-0003 D5). A rejection carries a result value of 0.</summary>
public readonly record struct CommandOutcome(CommandTicket Ticket, bool Applied, ReasonCode Reason, long ResultValue);

/// <summary>
/// The outcomes of the commands applied in the current step, for their emitters. They are not state: they are
/// neither saved nor hashed.
/// </summary>
public interface ICommandOutcomes
{
    /// <summary>False once the step in which the command applied is over.</summary>
    bool TryGet(CommandTicket ticket, out CommandOutcome outcome);
}

internal sealed class CommandOutcomes : ICommandOutcomes
{
    // Only looked up, never iterated. Reused between steps, so that it stops allocating.
    private readonly Dictionary<CommandTicket, CommandOutcome> _byTicket = [];

    // The same outcomes, in the order they applied.
    private readonly List<CommandOutcome> _inOrder = [];

    // A span, so that reading them at every step does not allocate.
    public ReadOnlySpan<CommandOutcome> InOrder => CollectionsMarshal.AsSpan(_inOrder);

    public bool TryGet(CommandTicket ticket, out CommandOutcome outcome) =>
        _byTicket.TryGetValue(ticket, out outcome);

    public void Add(in CommandOutcome outcome)
    {
        _byTicket.Add(outcome.Ticket, outcome);
        _inOrder.Add(outcome);
    }

    public void Clear()
    {
        _byTicket.Clear();
        _inOrder.Clear();
    }
}
