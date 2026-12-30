using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Tests.Guardado;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using TestWorld = TheGrass.Simulation.Tests.Water.WaterProcessesTests.TestWorld;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The channels of the grid reach the input of the water (obras hidráulicas 002, CA-02; ADR-0008 D7): a channel put
/// after the close of phase 1 of step n is published with the changes of step n + 1, and goes in its input.
/// </summary>
public sealed class ChannelEditsInputTests
{
    // The test world is a valley of 8 x 8 cells.
    private const int Side = 8;

    private static readonly FaceIndex East = EastFaceOf(3, 3);
    private static readonly FaceIndex South = new(EastFaceOf(4, 4).Value + 1);
    private static readonly FaceChannelRow Ditch = new(East, 50, 3_000, 1_415, 1_000, false);
    private static readonly FaceChannelRow SouthDitch = Ditch with { Face = South, LengthMm = 2_000 };

    [Fact]
    public void ChannelPutInStepN_IsInTheInputOfStepNPlusOne_AndOnlyThere()
    {
        using var world = new TestWorld();
        world.Run(1);

        world.PlaceChannels(Ditch);
        world.Run(2);

        Assert.Empty(world.Solver.Inputs[1].ChannelEdits);
        Assert.Equal([East], world.Solver.Inputs[2].ChannelEdits.Select(edit => edit.Face));
        Assert.Equal([new ChannelEdit(East, ChannelQuantisation.Of(Ditch, 100))], world.Solver.Inputs[2].ChannelEdits);
        Assert.Empty(world.Solver.Inputs[3].ChannelEdits);
    }

    [Fact]
    public void RemovedChannel_IsARemoval()
    {
        using var world = new TestWorld();
        world.PlaceChannels(Ditch);
        world.Run(1);

        world.RemoveChannels(East);
        world.Run(1);

        Assert.Equal([ChannelEdit.Removal(East)], world.Solver.Inputs[2].ChannelEdits);
    }

    [Fact]
    public void ChannelPutAndRemovedInTheSameStep_WithNoRowBefore_SendsNothing()
    {
        using var world = new TestWorld();
        world.Run(1);

        world.PlaceChannels(Ditch);
        world.RemoveChannels(East);
        world.Run(1);

        Assert.Empty(world.Solver.Inputs[2].ChannelEdits);
    }

    [Fact]
    public void ChannelChangedAndRemovedInTheSameStep_WithARowBefore_SendsOnlyTheRemoval()
    {
        using var world = new TestWorld();
        world.PlaceChannels(Ditch);
        world.Run(1);

        world.PlaceChannels(Ditch with { OpeningPermille = 0 });
        world.RemoveChannels(East);
        world.Run(1);

        Assert.Equal([ChannelEdit.Removal(East)], world.Solver.Inputs[2].ChannelEdits);
    }

    [Fact]
    public void ChannelsPutInOneStep_GoByFace()
    {
        using var world = new TestWorld();

        world.PlaceChannels(SouthDitch, Ditch);
        world.Run(1);

        Assert.Equal([East, South], world.Solver.Inputs[1].ChannelEdits.Select(edit => edit.Face));
        Assert.Equal(
            [
                new ChannelEdit(East, ChannelQuantisation.Of(Ditch, 100)),
                new ChannelEdit(South, ChannelQuantisation.Of(SouthDitch, 100)),
            ],
            world.Solver.Inputs[1].ChannelEdits);
    }

    // As with the bed: the solver loads only the water, so the first input brings every channel.
    [Fact]
    public void FirstInputAfterALoad_CarriesEveryChannelOfTheGrid()
    {
        using var saved = new TestWorld();
        saved.PlaceChannels(Ditch, SouthDitch);
        saved.Run(2);
        using var loaded = new TestWorld();

        SavableStateRoundTrip.Load(
            loaded.Terrain,
            SavableStateRoundTrip.Exported(saved.Terrain),
            loaded.Terrain.StateVersion,
            new OneSubstrate());
        loaded.Load(SavableStateRoundTrip.Exported(saved.Water.State), saved.CompletedSteps);
        loaded.Run(2);

        Assert.Equal([East, South], loaded.Solver.Inputs[3].ChannelEdits.Select(edit => edit.Face));
        Assert.Equal(saved.Solver.Inputs[1].ChannelEdits, loaded.Solver.Inputs[3].ChannelEdits);
        Assert.Empty(loaded.Solver.Inputs[4].ChannelEdits);
    }

    // Obras hidráulicas 048: the water gets 1 m and the grid, which is what is drawn and saved, keeps its 1 cm.
    [Fact]
    public void AFaceShorterThanTheMinimum_GoesWithTheMinimum_AndTheGridKeepsItsLength()
    {
        var tiny = Ditch with { LengthMm = 10 };
        using var world = new TestWorld();
        world.PlaceChannels(tiny);
        world.Run(1);
        world.PlaceChannels(tiny with { OpeningPermille = 500 });
        world.Run(1);

        // The first input takes the whole table, and the second only the face changed.
        Assert.Equal(100, Assert.Single(world.Solver.Inputs[1].ChannelEdits).Channel!.Value.LengthCm);
        Assert.Equal(100, Assert.Single(world.Solver.Inputs[2].ChannelEdits).Channel!.Value.LengthCm);
        Assert.True(world.Terrain.TryGetChannel(East, out var row));
        Assert.Equal(10, row.LengthMm);
    }

    // Obras hidráulicas 046: the ground that changes beside an end opens and shuts it, and its flow is saved.
    [Fact]
    public void DiggingBesideAnEnd_SendsItsOpenFace_AndASaveMidwayGivesTheSameHash()
    {
        var beyond = new CellIndex((3 * Side) + 5);
        var openFace = EastFaceOf(4, 3);
        using var saved = new TestWorld();
        saved.PlaceChannels(Ditch);
        saved.Deposit(new CellIndex((3 * Side) + 3), 20_000);
        saved.Run(2);
        saved.Excavate(beyond, 10_000);
        saved.Run(3);
        using var loaded = new TestWorld();
        SavableStateRoundTrip.Load(
            loaded.Terrain,
            SavableStateRoundTrip.Exported(saved.Terrain),
            loaded.Terrain.StateVersion,
            new OneSubstrate());
        loaded.Load(SavableStateRoundTrip.Exported(saved.Water.State), saved.CompletedSteps);

        saved.Run(100);
        loaded.Run(100);

        var sent = Assert.Single(saved.Solver.Inputs[3].ChannelEdits);
        Assert.Equal(openFace, sent.Face);
        Assert.True(sent.Channel!.Value.IsOpenEnd);
        Assert.NotEqual(0, saved.Solver.ExportState().WaterAt(beyond));
        Assert.Equal(saved.Hash(), loaded.Hash());
    }

    [Fact]
    public void WithoutChannels_NoInputCarriesAny()
    {
        using var world = new TestWorld();

        world.Run(3);

        Assert.All(world.Solver.Inputs.Values, input => Assert.Empty(input.ChannelEdits));
    }

    private static FaceIndex EastFaceOf(int x, int z) => new(2 * ((z * Side) + x));

    // The test world has one substrate, which keeps its number.
    private sealed class OneSubstrate : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException("The grid does not read the header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds)
        {
            Assert.Equal("substrates", table);

            return [.. savedTextIds.Select(_ => 0)];
        }
    }
}
