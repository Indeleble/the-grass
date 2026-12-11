using System;
using System.Linq;
using System.Reflection;
using TheGrass.Simulation.Commands;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

// ADR-0003 D1, D6 and D4; partida/tiempo, rule 12 and CA-23e2.
public class CommandRulesTests
{
    // [PREGUNTA: aplicada la recomendada — the commands that already break the rule are pinned here instead of being
    // changed outside this story. LotVariant is a class and the cause of a death is a text; each entry has to leave
    // this list when its command carries an integer id or a value.]
    private static readonly string[] KnownViolations =
    [
        "CancelReservationCommand.Variant: reference",
        "DieCommand.CauseId: reference",
        // The four of entries and exits met this rule only when both branches were joined (2026-12-11).
        "EnterResourceCommand.Flow.TextId: reference",
        "EnterResourceCommand.Lot: reference",
        "LeaveResourceCommand.Flow.TextId: reference",
        "LeaveResourceCommand.Variant: reference",
        "ReleaseCommitmentCommand.Variant: reference",
        "ReserveCommand.Variant: reference",
    ];

    // The types of the Terrain stage (ADR-0003 D4): the systems of the terrain grid add theirs here.
    private static readonly string[] TerrainStageTypes = [];

    private static Type[] SimulationTypes => Assembly.Load("TheGrass.Simulation").GetTypes();

    [Fact]
    public void CommandTypes_AreTheImplementersOfTheMarker()
    {
        var found = CommandRulesScanner.CommandTypes(
            [typeof(FixtureValidCommand), typeof(FixtureClassCommand), typeof(FixtureAmount), typeof(FixtureOwner)]);

        Assert.Equal([typeof(FixtureValidCommand), typeof(FixtureClassCommand)], found);
    }

    [Fact]
    public void CommandViolations_ValuesAndImmutableArraysOfValues_AreAccepted()
    {
        Assert.Empty(CommandRulesScanner.CommandViolations(typeof(FixtureValidCommand)));
    }

    [Theory]
    [InlineData(typeof(FixtureMutableCommand), "Amount: mutable")]
    [InlineData(typeof(FixtureFloatCommand), "Level: float")]
    [InlineData(typeof(FixtureDoubleCommand), "Quantity: double")]
    [InlineData(typeof(FixtureNestedDoubleCommand), "Share.Value: double")]
    [InlineData(typeof(FixtureReferenceCommand), "Target: reference")]
    [InlineData(typeof(FixtureStringCommand), "Name: reference")]
    [InlineData(typeof(FixtureStringRowsCommand), "Names[]: reference")]
    [InlineData(typeof(FixtureArrayCommand), "Cells: reference")]
    [InlineData(typeof(FixtureMethodCommand), "Doubled: business method")]
    [InlineData(typeof(FixtureComputedCommand), "get_IsEmpty: business method")]
    public void CommandViolations_OneBrokenRule_IsNamed(Type command, string expected)
    {
        var violations = CommandRulesScanner.CommandViolations(command);

        Assert.Equal([$"{command.Name}.{expected}"], violations);
    }

    [Fact]
    public void CommandViolations_AClassAsCommand_IsNamed()
    {
        var violations = CommandRulesScanner.CommandViolations(typeof(FixtureClassCommand));

        Assert.Contains("FixtureClassCommand: not a struct", violations);
    }

    [Fact]
    public void Simulation_Commands_BreakNoRuleBeyondTheKnownOnes()
    {
        var violations = CommandRulesScanner.CommandTypes(SimulationTypes)
            .SelectMany(CommandRulesScanner.CommandViolations)
            .Order(StringComparer.Ordinal);

        Assert.Equal(KnownViolations, violations);
    }

    [Theory]
    [InlineData(typeof(FixtureIntruder), "FixtureIntruder(terrain)")]
    [InlineData(typeof(FixtureIntruderOfMany), "FixtureIntruderOfMany(editors)")]
    public void WriteAccessViolations_ATypeThatIsNotAHandler_IsNamed(Type type, string expected)
    {
        Assert.Equal([expected], CommandRulesScanner.WriteAccessViolations(type));
    }

    [Fact]
    public void WriteAccessViolations_AHandler_IsAllowed()
    {
        Assert.Empty(CommandRulesScanner.WriteAccessViolations(typeof(FixtureHandler)));
    }

    [Fact]
    public void Simulation_WriteInterfaces_AreOnlyGivenToHandlers()
    {
        var violations = SimulationTypes.SelectMany(CommandRulesScanner.WriteAccessViolations);

        Assert.Empty(violations);
    }

    [Fact]
    public void Registrations_ListsEveryRegisteredTypeInOrder()
    {
        var registry = new CommandTypeRegistry();
        registry.Register<FixtureValidCommand, FixtureOwner>(
            FixtureValidCommand.Declaration, FixtureValidCommand.CheckShape);
        registry.Register<FixtureTerrainCommand, FixtureOwner>(
            FixtureTerrainCommand.Declaration, static (in FixtureTerrainCommand _) => null);

        Assert.Equal(
            ["fixture.valid", "fixture.dig"],
            registry.Registrations.Select(registration => registration.Declaration.TextId));
    }

    [Fact]
    public void TerrainStageIds_ARegisteredTerrainCommand_IsSeen()
    {
        var registry = CommandRulesScanner.RegistryOf([typeof(FixtureValidCommand), typeof(FixtureTerrainCommand)]);

        Assert.Equal(["fixture.dig"], CommandRulesScanner.TerrainStageIds(registry));
    }

    [Fact]
    public void Simulation_TerrainStage_HoldsTheFixedList()
    {
        var commands = CommandRulesScanner.CommandTypes(SimulationTypes).ToList();
        var registry = CommandRulesScanner.RegistryOf(commands);

        Assert.Equal(commands.Count, registry.Registrations.Count);
        Assert.Equal(TerrainStageTypes, CommandRulesScanner.TerrainStageIds(registry));
    }
}
