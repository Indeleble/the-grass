using System.Collections.Immutable;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Tests.Architecture;

// Commands and types written to break, or to keep, one rule each.
internal sealed class FixtureOwner;

internal readonly record struct FixtureAmount(long Value);

internal readonly record struct FixtureRatioInDouble(double Value);

internal readonly record struct FixtureValidCommand(
    FixtureAmount Amount, int? Optional, ApplyStage Mode, ImmutableArray<FixtureAmount> Rows)
    : ICommand<FixtureOwner>
{
    public static CommandDeclaration Declaration { get; } =
        new("fixture.valid", Version: 1, ApplyStage.General, [CommandOrigin.System]);

    public static string? CheckShape(in FixtureValidCommand command) => null;
}

internal record struct FixtureMutableCommand(int Amount) : ICommand<FixtureOwner>;

internal readonly record struct FixtureFloatCommand(float Level) : ICommand<FixtureOwner>;

internal readonly record struct FixtureDoubleCommand(double Quantity) : ICommand<FixtureOwner>;

internal readonly record struct FixtureNestedDoubleCommand(FixtureRatioInDouble Share) : ICommand<FixtureOwner>;

internal readonly record struct FixtureReferenceCommand(FixtureOwner Target) : ICommand<FixtureOwner>;

internal readonly record struct FixtureStringCommand(string Name) : ICommand<FixtureOwner>;

internal readonly record struct FixtureStringRowsCommand(ImmutableArray<string> Names) : ICommand<FixtureOwner>;

internal readonly record struct FixtureArrayCommand(int[] Cells) : ICommand<FixtureOwner>;

internal readonly record struct FixtureMethodCommand(int Amount) : ICommand<FixtureOwner>
{
    public int Doubled() => Amount * 2;
}

internal readonly record struct FixtureComputedCommand(int Amount) : ICommand<FixtureOwner>
{
    public bool IsEmpty => Amount == 0;
}

internal sealed record FixtureClassCommand(int Amount) : ICommand<FixtureOwner>;

internal readonly record struct FixtureTerrainCommand(int Cell) : ICommand<FixtureOwner>
{
    public static CommandDeclaration Declaration { get; } =
        new("fixture.dig", Version: 1, ApplyStage.Terrain, [CommandOrigin.System]);
}

internal interface IFixtureWriteAccess : IOwnerWriteAccess;

internal sealed class FixtureIntruder(IFixtureWriteAccess terrain)
{
    public IFixtureWriteAccess Terrain => terrain;
}

internal sealed class FixtureIntruderOfMany(ImmutableArray<IFixtureWriteAccess> editors)
{
    public ImmutableArray<IFixtureWriteAccess> Editors => editors;
}

internal sealed class FixtureHandler(IFixtureWriteAccess terrain) : ICommandHandler<FixtureValidCommand>
{
    public IFixtureWriteAccess Terrain => terrain;

    public CommandResult Validate(in FixtureValidCommand command, in CommandContext context) =>
        new(IsValid: true, ReasonCode.None);

    public long Apply(in FixtureValidCommand command, in CommandContext context) => 0;
}
