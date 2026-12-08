using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// Opens the sheet of one founder of the given age. It carries no sex, orientation or name: the life cycle
/// rolls them (ciclo-de-vida, rule 24). The result value of applying it is the id of the new settler.
/// </summary>
public readonly record struct CreateFounderCommand : ICommand<SettlerTable>
{
    /// <summary>
    /// Throws <see cref="ArgumentOutOfRangeException"/> on a negative age, which fails the creation of the game
    /// that was sending it (ADR-0024 D4).
    /// </summary>
    public CreateFounderCommand(Ratio ageYears)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ageYears.Numerator, nameof(ageYears));
        AgeYears = ageYears;
    }

    public static CommandDeclaration Declaration { get; } =
        new("lifecycle.create_founder", 1, ApplyStage.General, [CommandOrigin.System]);

    public Ratio AgeYears { get; }
}
