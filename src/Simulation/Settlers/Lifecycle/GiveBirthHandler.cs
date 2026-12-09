using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>Why a <see cref="GiveBirthCommand"/> is rejected.</summary>
public static class BirthRejections
{
    public static ReasonCode MotherNotAlive => new(1);

    public static ReasonCode UnknownFather => new(2);
}

/// <summary>
/// Applies <see cref="GiveBirthCommand"/> (ciclo-de-vida, rule 16). It runs on the Births stage, after every
/// death of the step, so a mother who dies in it is already Deceased. The partner link is not read: the father
/// may be dead or the couple dissolved and the child is born all the same. No home is checked or reserved here.
/// </summary>
public sealed class GiveBirthHandler(SettlerTable settlers, SettlerTraitsRoller traits, IBirthSubscribers subscribers)
    : ICommandHandler<GiveBirthCommand>
{
    public CommandResult Validate(in GiveBirthCommand command, in CommandContext context)
    {
        if (!settlers.IsAlive(command.Mother))
        {
            return new CommandResult(IsValid: false, BirthRejections.MotherNotAlive);
        }

        return settlers.TryGet(command.Father, out _)
            ? new CommandResult(IsValid: true, ReasonCode.None)
            : new CommandResult(IsValid: false, BirthRejections.UnknownFather);
    }

    public long Apply(in GiveBirthCommand command, in CommandContext context)
    {
        // Sheets are never removed, so the next id follows the count; the traits are keyed by it.
        var traitsOfChild = traits.Roll(new SettlerId(settlers.Count + 1));
        var child = settlers.Add(
            new NewSettler(
                traitsOfChild.Sex,
                traitsOfChild.Orientation,
                traitsOfChild.Name,
                command.BirthCounter,
                command.Mother,
                command.Father));
        subscribers.ChildBorn(child, command.Mother, command.Father);

        // This command type declares no result value.
        return 0;
    }
}
