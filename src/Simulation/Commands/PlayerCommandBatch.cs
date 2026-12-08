using System.Collections.Immutable;

namespace TheGrass.Simulation.Commands;

/// <summary>Several orders that enter one and the same step (ADR-0003 D6).</summary>
public interface IPlayerCommandBatch
{
    void Add<TCommand>(in TCommand command)
        where TCommand : struct;

    ImmutableArray<CommandTicket> Deliver();
}
