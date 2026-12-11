using System;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The causes of death of the base game.</summary>
public static class DeathCauses
{
    public const string NaturalCauses = "natural_causes";
    public const string WaterDeprivation = "water_deprivation";
    public const string FoodDeprivation = "food_deprivation";
    public const string HeatDeprivation = "heat_deprivation";

    /// <summary>What <see cref="CodeOf"/> answers for a cause it does not know.</summary>
    public const int NoCode = 0;

    /// <summary>The number a sheet keeps for a cause.</summary>
    // Internal values that enter the state: they are never renumbered nor derived from what is loaded.
    public static int CodeOf(string? causeId) => causeId switch
    {
        NaturalCauses => 1,
        WaterDeprivation => 2,
        FoodDeprivation => 3,
        HeatDeprivation => 4,
        _ => NoCode,
    };

    public static bool IsKnown(int code) => code is >= 1 and <= 4;

    /// <summary>The text id of the cause a sheet keeps.</summary>
    public static string IdOf(int code) => code switch
    {
        1 => NaturalCauses,
        2 => WaterDeprivation,
        3 => FoodDeprivation,
        4 => HeatDeprivation,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "There is no such cause of death."),
    };
}

/// <summary><c>lifecycle.die</c>: the only way a settler dies (ciclo-de-vida, rule 8).</summary>
public readonly record struct DieCommand(SettlerId Settler, int CauseCode) : ICommand<SettlerTable>
{
    public static CommandDeclaration Declaration { get; } =
        new("lifecycle.die", Version: 1, ApplyStage.General, [CommandOrigin.System]);

    public static string? CheckShape(in DieCommand command)
    {
        if (command.Settler == default)
        {
            return "it names no settler";
        }

        return DeathCauses.IsKnown(command.CauseCode)
            ? null
            : $"{command.CauseCode} is not a cause of death";
    }
}
