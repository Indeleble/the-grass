using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// <c>lifecycle.give_birth</c>: one child of these parents (ciclo-de-vida, rule 16). The child has no id yet:
/// it is given when the command applies.
/// </summary>
public readonly record struct GiveBirthCommand(SettlerId Father, SettlerId Mother, Ratio BirthCounter)
    : ICommand<SettlerTable>
{
    public static CommandDeclaration Declaration { get; } =
        new("lifecycle.give_birth", Version: 1, ApplyStage.General, [CommandOrigin.System]);

    public static string? CheckShape(in GiveBirthCommand command)
    {
        if (command.Father == default || command.Mother == default)
        {
            return "it does not name both parents";
        }

        return command.Father == command.Mother ? "the father and the mother are the same settler" : null;
    }
}
