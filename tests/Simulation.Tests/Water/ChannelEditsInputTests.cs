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
        Assert.Equal([new ChannelEdit(East, ChannelQuantisation.Of(Ditch))], world.Solver.Inputs[2].ChannelEdits);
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
                new ChannelEdit(East, ChannelQuantisation.Of(Ditch)),
                new ChannelEdit(South, ChannelQuantisation.Of(SouthDitch)),
            ],
            world.Solver.Inputs[1].ChannelEdits);
    }

    // As LoadedBedEdits with the bed: the solver loads only the water, so the first input brings every channel.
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
