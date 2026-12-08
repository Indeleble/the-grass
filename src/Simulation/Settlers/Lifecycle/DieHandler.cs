using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>Where a death is published for the systems that react to it.</summary>
public interface IDeathEvents
{
    /// <summary>Called once per death, with the sheet already Deceased.</summary>
    void SettlerDied(SettlerId settler);
}

/// <summary>Why a <see cref="DieCommand"/> is rejected.</summary>
public static class DieRejections
{
    public static ReasonCode UnknownSettler => new(1);

    public static ReasonCode AlreadyDeceased => new(2);
}

/// <summary>
/// Applies <see cref="DieCommand"/>, with no chance involved. The partner links of both sheets are left as they
/// are: a living settler whose partner is Deceased is widowed since the counter of that death.
/// </summary>
public sealed class DieHandler(SettlerTable settlers, Calendar calendar, IDeathEvents events)
    : ICommandHandler<DieCommand>
{
    public CommandResult Validate(in DieCommand command, in CommandContext context)
    {
        if (!settlers.TryGet(command.Settler, out var record))
        {
            return new CommandResult(IsValid: false, DieRejections.UnknownSettler);
        }

        return record.State == LifecycleState.Deceased
            ? new CommandResult(IsValid: false, DieRejections.AlreadyDeceased)
            : new CommandResult(IsValid: true, ReasonCode.None);
    }

    public long Apply(in DieCommand command, in CommandContext context)
    {
        var counter = NaturalDays.At(calendar, context.Key.Step);
        var age = SettlerAge.YearsAt(counter, settlers.Get(command.Settler).BirthCounter);
        settlers.MarkDeceased(command.Settler, new Death(counter, age, DeathCauses.CodeOf(command.CauseId)));
        events.SettlerDied(command.Settler);

        // This command type declares no result value.
        return 0;
    }
}
