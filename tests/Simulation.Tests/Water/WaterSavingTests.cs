using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Tests.Guardado;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Simulation.Tests.Water.WaterProcessesTests;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The section of the water in a save (historia hidrologia-016): the walled valley of the process tests, saved at a
/// step boundary and loaded into a world just built.
/// </summary>
public sealed class WaterSavingTests
{
    private const int StormStep = 4;
    private const int LastStep = 14;

    // The step count, then the number of cells, then the water of cell 0.
    private const int CellCountOffset = sizeof(long);
    private const int FirstCellOffset = CellCountOffset + sizeof(int);

    // After the 8 × 8 cells, the number of faces and the flow of face 0.
    private const int FirstRemainderOffset = FirstCellOffset + (8 * 8 * sizeof(int)) + sizeof(int) + sizeof(double);

    // CA-22d. At 3 before the storm, at 7 with the sheet asked for at 6 and not yet published, at 10 with it
    // published; with requests asked between steps at every cut.
    [Theory]
    [InlineData(3)]
    [InlineData(7)]
    [InlineData(10)]
    public void SavedMidway_LoadedAndContinued_HashesAsWithoutSaving(int cut)
    {
        using var uncut = Scripted();
        using var saved = Scripted();
        uncut.Run(cut);
        saved.Run(cut);
        AskBetweenSteps(uncut);
        AskBetweenSteps(saved);

        using var loaded = Scripted();
        loaded.Load(SavableStateRoundTrip.Exported(saved.Water.State), saved.CompletedSteps);

        Assert.Equal(uncut.Hash(), loaded.Hash());
        for (var step = cut + 1; step <= LastStep; step++)
        {
            uncut.Run(1);
            loaded.Run(1);
            Assert.Equal(uncut.Hash(), loaded.Hash());
            Assert.Equal(uncut.WaterOfCells(), loaded.WaterOfCells());
        }
    }

    // What the other systems read until the next subphase 2c (review of 2026-12-13, point 5; debt of historia 008).
    [Fact]
    public void PublishedSheetAndSummary_AreLoaded()
    {
        using var saved = Scripted();
        saved.Run(10);

        using var loaded = Scripted();
        loaded.Load(SavableStateRoundTrip.Exported(saved.Water.State), saved.CompletedSteps);

        var sheet = Assert.IsType<WaterSheet>(loaded.Water.Publication.Sheet);
        Assert.Equal(saved.Water.Publication.Sheet!.Step, sheet.Step);
        Assert.Equal(saved.Water.Publication.Sheet.Water.ToArray(), sheet.Water.ToArray());
        Assert.Equal(saved.Water.Publication.Summary!.Step, loaded.Water.Publication.Summary?.Step);
    }

    // Historia 025: the states of the day and the days without visible water.
    [Fact]
    public void CellStatesOfTheDay_AreLoaded()
    {
        using var uncut = DayWorld();
        using var saved = DayWorld();
        const int evaluated = 7;
        uncut.Run(evaluated);
        saved.Run(evaluated);

        using var loaded = DayWorld();
        loaded.Load(SavableStateRoundTrip.Exported(saved.Water.State), saved.CompletedSteps);

        var cells = Enumerable.Range(0, 8 * 8).Select(cell => new CellIndex(cell)).ToArray();
        Assert.Equal(cells.Select(saved.Water.CellStates.At), cells.Select(loaded.Water.CellStates.At));
        Assert.Equal(
            cells.Select(saved.Water.CellStates.DaysWithoutSheetAt), cells.Select(loaded.Water.CellStates.DaysWithoutSheetAt));
        Assert.Contains(CellWaterState.Wet, cells.Select(loaded.Water.CellStates.At));
        uncut.Run(1);
        loaded.Run(1);
        Assert.Equal(uncut.Hash(), loaded.Hash());
    }

    [Fact]
    public void Section_RoundTrips_UnderItsEnglishNameAndVersion()
    {
        using var saved = Scripted();
        saved.Run(7);
        AskBetweenSteps(saved);
        using var target = Scripted();

        SavableStateRoundTrip.Check(
            saved.Water.State,
            target.Water.State,
            _ => saved.Water.Requests.Deposit(new WaterDeposit(new CellIndex(At(5, 5)), 10)));

        Assert.Equal("water", saved.Water.State.SystemId);
        Assert.Equal(4, saved.Water.State.StateVersion);
    }

    [Fact]
    public void TruncatedSection_FailsWithTheDiagnosticOfTheSave()
    {
        using var saved = Scripted();
        saved.Run(10);
        AskBetweenSteps(saved);
        var exported = SavableStateRoundTrip.Exported(saved.Water.State);
        using var target = Scripted();

        for (var length = 0; length < exported.Length; length++)
        {
            var cut = exported.AsMemory(0, length);
            Assert.Throws<InvalidDataException>(() => Import(target, cut, target.Water.State.StateVersion));
        }
    }

    // No migration exists yet: version 4 (historia 024, the returns not yet closed) is the only one.
    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(5)]
    public void SectionOfAnotherVersion_FailsNamingTheWater(int savedStateVersion)
    {
        using var saved = Scripted();
        saved.Run(3);
        using var target = Scripted();

        var error = Assert.Throws<InvalidDataException>(() => Import(
            target, SavableStateRoundTrip.Exported(saved.Water.State), savedStateVersion));

        Assert.Contains("'water'", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(CellCountOffset, 63)]
    [InlineData(FirstCellOffset, -1)]
    public void SectionOfAnotherMapOrWithNegativeWater_Fails(int offset, int value)
    {
        using var saved = Scripted();
        saved.Run(3);
        var exported = SavableStateRoundTrip.Exported(saved.Water.State);
        BinaryPrimitives.WriteInt32LittleEndian(exported.AsSpan(offset), value);
        using var target = Scripted();

        Assert.Throws<InvalidDataException>(() => Import(target, exported, target.Water.State.StateVersion));
    }

    // CA-H050-1: a remainder of a whole unit or more is a corrupt save, not an overflow steps later in FaceCarry.
    [Theory]
    [InlineData(WaterKernelCoefficients.RemainderScale)]
    [InlineData(-WaterKernelCoefficients.RemainderScale)]
    [InlineData(int.MinValue)]
    public void SectionWithARemainderOfAWholeUnitOrMore_Fails(int remainder)
    {
        using var saved = Scripted();
        saved.Run(3);
        var exported = SavableStateRoundTrip.Exported(saved.Water.State);
        BinaryPrimitives.WriteInt32LittleEndian(exported.AsSpan(FirstRemainderOffset), remainder);
        using var target = Scripted();
        var before = SavableStateRoundTrip.Exported(target.Water.State);

        var error = Assert.Throws<InvalidDataException>(
            () => Import(target, exported, target.Water.State.StateVersion));

        Assert.Contains("remainder", error.Message, StringComparison.Ordinal);
        Assert.Equal(before, SavableStateRoundTrip.Exported(target.Water.State));
    }

    [Theory]
    [InlineData(WaterKernelCoefficients.RemainderScale - 1)]
    [InlineData(-(WaterKernelCoefficients.RemainderScale - 1))]
    public void SectionWithTheLargestRemainderBelowAWholeUnit_Loads(int remainder)
    {
        using var saved = Scripted();
        saved.Run(3);
        var exported = SavableStateRoundTrip.Exported(saved.Water.State);
        BinaryPrimitives.WriteInt32LittleEndian(exported.AsSpan(FirstRemainderOffset), remainder);
        using var target = Scripted();

        Import(target, exported, target.Water.State.StateVersion);

        Assert.Equal(exported, SavableStateRoundTrip.Exported(target.Water.State));
    }

    private static void Import(TestWorld target, ReadOnlyMemory<byte> section, int savedStateVersion) =>
        target.Water.State.ImportState(new CanonicalReader(section), savedStateVersion, new NoContent());

    // A storm, a deposit, a withdrawal and a sheet asked for, all through the processes.
    private static TestWorld Scripted()
    {
        var world = new TestWorld(stormStep: StormStep);
        world.OnCommands = step =>
        {
            switch (step)
            {
                case 2:
                    world.Water.Requests.Deposit(new WaterDeposit(new CellIndex(At(4, 4)), 2_000));
                    break;
                case 6:
                    world.Water.Requests.Withdraw(new WaterWithdrawal(new CellIndex(At(4, 4)), 1, 1, 300));
                    world.Water.Publication.RequestSheet();
                    break;
            }
        };

        return world;
    }

    // Requests a save finds unclosed: they belong to the next step.
    private static void AskBetweenSteps(TestWorld world)
    {
        world.Water.Requests.Withdraw(new WaterWithdrawal(new CellIndex(At(3, 4)), 2, 5, 40));
        world.Water.Requests.Transfer(
            new WaterTransfer(new CellIndex(At(4, 4)), new CellIndex(At(5, 3)), 1, 6, 70));
        world.Water.Requests.Deposit(new WaterDeposit(new CellIndex(At(2, 5)), 900));
    }

    // The water refers to no content.
    internal sealed class NoContent : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException("The water reads no header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            throw new NotSupportedException($"The water has no content table '{table}'.");
    }
}
