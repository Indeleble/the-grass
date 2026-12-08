using System;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The causes of death of the base game.</summary>
public static class DeathCauses
{
    public const string Risk = "risk";
    public const string WaterDeprivation = "water_deprivation";
    public const string FoodDeprivation = "food_deprivation";
    public const string HeatDeprivation = "heat_deprivation";

    public static int CodeOf(string? causeId) => throw new NotImplementedException();
}

/// <summary><c>lifecycle.die</c>: the only way a settler dies (ciclo-de-vida, rule 8).</summary>
public readonly record struct DieCommand(SettlerId Settler, string CauseId) : ICommand<SettlerTable>
{
    public static CommandDeclaration Declaration => throw new NotImplementedException();

    public static string? CheckShape(in DieCommand command) => throw new NotImplementedException();
}
