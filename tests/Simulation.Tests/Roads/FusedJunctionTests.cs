using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Simulation.Tests.Roads.CutUnfinishedRoadGame;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>
/// Story herramientas-de-trazado 127: two junctions close to each other are one platform, and what changes at a node of it
/// changes the orders of the roads at the other; over the mounted game of 114.
/// </summary>
public sealed class FusedJunctionTests
{
    private const int StepsToBuild = 10;

    private static readonly Mm2 West = new(12_000, 32_000);
    private static readonly Mm2 East = new(54_000, 32_000);

    // Seven metres apart: with roads of four, less than ten makes them one.
    private static readonly RoadPlan South = Along(new(29_000, 32_000), new(29_000, 54_000));
    private static readonly RoadPlan North = Along(new(36_000, 32_000), new(36_000, 12_000));

    private static readonly Func<int, int, int> Southwards = (_, z) => z;

    // CA-H127-1
    [Theory]
    [InlineData(Removal.Delete)]
    [InlineData(Removal.Cancel)]
    [InlineData(Removal.Dismantle)]
    [InlineData(Removal.Move)]
    public void Remove_ARoadOfAFusedJunction_LeavesTheOtherWithTheLevelsItWouldHaveWithoutIt(Removal removal)
    {
        var isFinished = removal != Removal.Cancel;
        var (game, third) = Started(isFinished);
        var (alone, gone) = Started(isFinished);
        var left = game.Lay(North);
        Remove(alone, gone, removal);
        var expected = LevelsOf(alone, alone.Lay(North));

        Remove(game, third, removal);

        Assert.Equal(expected, LevelsOf(game, left));
    }

    // CA-H127-2
    [Fact]
    public void Build_ASecondRoadCloseToOneNotStarted_LeavesThePlatformOfBothOnItsPlane()
    {
        var game = new CutUnfinishedRoadGame(Southwards);
        game.MustBuild(Along(West, East));
        game.MustBuild(South);
        var platform = Assert.Single(game.Surface(North).Platforms);

        game.MustBuild(North);

        game.Run(StepsToBuild);
        Assert.All(game.Live, section => Assert.Equal(RoadSectionState.Built, section.Condition.State));
        Assert.All(platform.Cells, cell => Assert.Equal(platform.Plane.HeightAt(CentreOf(cell)), game.LevelOf(cell)));
    }

    private static (CutUnfinishedRoadGame Game, RoadSectionId Third) Started(bool isFinished)
    {
        var game = new CutUnfinishedRoadGame(Southwards);
        game.MustBuild(Along(West, East));
        if (!isFinished)
        {
            game.Run(StepsToBuild);
            return (game, game.Lay(South));
        }

        var third = game.Lay(South);
        game.Run(StepsToBuild);
        return (game, third);
    }

    private static TargetCell[] LevelsOf(CutUnfinishedRoadGame game, RoadSectionId section) =>
        game.Network.WorkOrderOf(section) is { } order ? game.TargetsOf([order]) : [];

    private static void Remove(CutUnfinishedRoadGame game, RoadSectionId section, Removal removal)
    {
        var road = game.Network.Section(section).Road;
        var outcome = removal switch
        {
            Removal.Delete => game.Delete(section),
            Removal.Cancel => game.Cancel(road),
            Removal.Dismantle => game.Dismantle(road),
            _ => game.Move(game.NodeAt(new(29_000, 54_000)), new(24_000, 52_000)),
        };
        Assert.True(outcome.Applied, $"rejected: {outcome.Reason.Id}");
    }

    public enum Removal
    {
        Delete,
        Cancel,
        Dismantle,
        Move,
    }
}
