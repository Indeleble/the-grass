using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Settlers.Lifecycle;

public readonly record struct CreateFounderCommand : ICommand<SettlerTable>
{
    public CreateFounderCommand(Ratio ageYears) => AgeYears = ageYears;

    public static CommandDeclaration Declaration => throw new NotImplementedException();

    public Ratio AgeYears { get; }
}
