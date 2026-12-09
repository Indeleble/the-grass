using System;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>Why a <see cref="GiveBirthCommand"/> is rejected.</summary>
public static class BirthRejections
{
    public static ReasonCode MotherNotAlive => new(1);

    public static ReasonCode UnknownFather => new(2);
}

/// <summary>Applies <see cref="GiveBirthCommand"/> (ciclo-de-vida, rule 16). Skeleton: not implemented yet.</summary>
public sealed class GiveBirthHandler(SettlerTable settlers, SettlerTraitsRoller traits, IBirthSubscribers subscribers)
    : ICommandHandler<GiveBirthCommand>
{
    public CommandResult Validate(in GiveBirthCommand command, in CommandContext context) =>
        new(IsValid: settlers.Count < 0, ReasonCode.None);

    public long Apply(in GiveBirthCommand command, in CommandContext context)
    {
        _ = (traits, subscribers);
        return 0;
    }
}
