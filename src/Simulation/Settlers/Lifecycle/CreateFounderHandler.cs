using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>Writes the sheet of a founder: no parents, no partner and alive (ciclo-de-vida, rule 24).</summary>
public sealed class CreateFounderHandler : ICommandHandler<CreateFounderCommand>
{
    // Taken from the age formula, so that the length of the mean natural year is written in one place only.
    private static readonly Ratio YearsPerNaturalDay = SettlerAge.YearsAt(new Ratio(1, 1), new Ratio(0, 1));

    private readonly SettlerTable _settlers;
    private readonly SettlerTraitsRoller _traits;

    public CreateFounderHandler(SettlerTable settlers, SettlerTraitsRoller traits)
    {
        ArgumentNullException.ThrowIfNull(settlers);
        ArgumentNullException.ThrowIfNull(traits);
        _settlers = settlers;
        _traits = traits;
    }

    // Nothing in the state can refuse a founder; the age is checked when the command is built.
    public CommandResult Validate(in CreateFounderCommand command, in CommandContext context) =>
        new(true, ReasonCode.None);

    public long Apply(in CreateFounderCommand command, in CommandContext context)
    {
        // Sheets are never removed, so the next id follows the count; the traits are keyed by it.
        var traits = _traits.Roll(new SettlerId(_settlers.Count + 1));
        var founder = new NewSettler(traits.Sex, traits.Orientation, traits.Name, BirthCounterAt(command.AgeYears));
        return _settlers.Add(founder).Value;
    }

    // The counter of natural days is 0 when the game starts, so the birth lies the whole age before it.
    private static Ratio BirthCounterAt(Ratio ageYears) =>
        RatioMath.Subtract(new Ratio(0, 1), RatioMath.Divide(ageYears, YearsPerNaturalDay));
}
