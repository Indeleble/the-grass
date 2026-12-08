using System;

namespace TheGrass.Simulation.Commands;

/// <summary>
/// The only way the player's orders reach the simulation (ADR-0003 D8). Safe to call from any thread.
/// </summary>
public interface IPlayerCommandInbox
{
    /// <summary>How many orders are queued: given, not yet sealed with a step.</summary>
    int QueuedCount { get; }

    CommandTicket Submit<TCommand>(in TCommand command)
        where TCommand : struct;

    IPlayerCommandBatch BeginBatch();

    bool TryWithdraw(CommandTicket ticket);
}
