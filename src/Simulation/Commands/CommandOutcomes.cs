using System;

namespace TheGrass.Simulation.Commands;

/// <summary>What applying one command gave (ADR-0003 D5). A rejection carries a result value of 0.</summary>
public readonly record struct CommandOutcome(CommandTicket Ticket, bool Applied, ReasonCode Reason, long ResultValue);

/// <summary>The outcomes of the commands applied in the current step.</summary>
public interface ICommandOutcomes
{
    /// <summary>False once the step in which the command applied is over.</summary>
    bool TryGet(CommandTicket ticket, out CommandOutcome outcome);
}

internal sealed class CommandOutcomes : ICommandOutcomes
{
    public bool TryGet(CommandTicket ticket, out CommandOutcome outcome) => throw new NotImplementedException();
}
