using System;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>Where a death is published for the systems that react to it.</summary>
public interface IDeathEvents
{
    void SettlerDied(SettlerId settler);
}

/// <summary>Why a <see cref="DieCommand"/> is rejected.</summary>
public static class DieRejections
{
    public static ReasonCode UnknownSettler => new(1);

    public static ReasonCode AlreadyDeceased => new(2);
}

/// <summary>Applies <see cref="DieCommand"/>.</summary>
public sealed class DieHandler(SettlerTable settlers, Calendar calendar, IDeathEvents events)
    : ICommandHandler<DieCommand>
{
    public CommandResult Validate(in DieCommand command, in CommandContext context) =>
        throw new NotImplementedException($"{settlers} {calendar} {events}");

    public long Apply(in DieCommand command, in CommandContext context) => throw new NotImplementedException();
}
