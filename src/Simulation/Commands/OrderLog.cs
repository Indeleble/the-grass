using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Commands;

public readonly record struct OrderResult(bool Applied, ReasonCode Reason, long ResultValue);

public abstract record LoggedOrder(long Step, long Sequence, OrderResult Result)
{
    internal abstract void SubmitTo(IPlayerCommandInbox inbox);
}

public sealed record LoggedOrder<TCommand>(long Step, long Sequence, TCommand Command, OrderResult Result)
    : LoggedOrder(Step, Sequence, Result)
    where TCommand : struct
{
    internal override void SubmitTo(IPlayerCommandInbox inbox) => throw new NotImplementedException();
}

public sealed class OrderLog
{
    public IReadOnlyList<LoggedOrder> Orders => throw new NotImplementedException();
}
