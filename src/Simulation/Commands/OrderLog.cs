using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace TheGrass.Simulation.Commands;

/// <summary>What applying an order of the player gave: its <see cref="CommandOutcome"/> without the ticket.</summary>
public readonly record struct OrderResult(bool Applied, ReasonCode Reason, long ResultValue)
{
    /// <summary>
    /// Of an order recorded before its owner answered. No order gives it: a rejection always has a reason.
    /// </summary>
    public static OrderResult Unknown => new(false, ReasonCode.None, 0);
}

/// <summary>
/// An order of the player as it was applied: its step, the sequence of its <see cref="CommandKey"/> and what it
/// gave. The player is a single emitter, so no emitter is named, and there is no ticket, whose number only means
/// something while the game runs. The command itself is in <see cref="LoggedOrder{TCommand}"/>.
/// </summary>
public abstract record LoggedOrder(long Step, long Sequence, OrderResult Result)
{
    internal abstract void SubmitTo(IPlayerCommandInbox inbox);
}

/// <remarks>
/// Equality compares an array of the command by reference: to know whether two orders say the same, as after reading
/// a log, compare the bytes <see cref="CommandCodecs.WriteOrderLog"/> writes for them.
/// </remarks>
public sealed record LoggedOrder<TCommand>(long Step, long Sequence, TCommand Command, OrderResult Result)
    : LoggedOrder(Step, Sequence, Result)
    where TCommand : struct
{
    internal override void SubmitTo(IPlayerCommandInbox inbox) => inbox.Submit(Command);
}

/// <summary>
/// The orders of the player that have been applied or rejected; commands of systems and mods are never in it,
/// because a replay makes them again (ADR-0003 D5). It is ordered by step and sequence, which is the order the
/// orders were given in and not the order they applied in when the stages differ. It is not thread-safe.
/// </summary>
public sealed class OrderLog
{
    private readonly List<LoggedOrder> _orders = [];
    private readonly ReadOnlyCollection<LoggedOrder> _view;

    internal OrderLog() => _view = _orders.AsReadOnly();

    public IReadOnlyList<LoggedOrder> Orders => _view;

    // Orders arrive as they apply, so a later stage or instant can bring an earlier sequence after a later one.
    internal void Add(LoggedOrder order)
    {
        var index = _orders.Count;
        while (index > 0 && _orders[index - 1].Step == order.Step && _orders[index - 1].Sequence > order.Sequence)
        {
            index--;
        }

        _orders.Insert(index, order);
    }
}
