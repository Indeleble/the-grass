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

    // CA-H129-1: the road that was there takes a ramp to the new platform, as if it had been drawn after it.
    [Fact]
    public void Build_AThirdRoadAtABendNotStarted_LeavesTheGroundOfTheOtherOrder()
    {
        var bend = new Mm2(36_000, 32_000);
        RoadPlan[] roads = [Along(bend, West), Along(bend, new(36_000, 54_000)), Along(bend, new(36_000, 12_000))];
        var expected = GroundOnceBuilt([roads[0], roads[2], roads[1]]);

        Assert.Equal(expected, GroundOnceBuilt(roads));
    }

    // CA-H129-2: without the ramp, the road not begun would be too steep beside the platform of both.
    [Fact]
    public void Build_AThirdRoadAtABendCloseToARoadNotStarted_IsAppliedAsThePreviewSays()
    {
        static int Hillside(int x, int z) => x + (z / 2);
        static RoadPlan Drawn(Mm2 from, Mm2 to) =>
            Sloped(from, to, 100_000 + Hillside(from.X, from.Z), 100_000 + Hillside(to.X, to.Z));
        var bend = new Mm2(36_000, 32_000);
        var game = new CutUnfinishedRoadGame(Hillside);
        game.MustBuild(Drawn(bend, West));
        game.MustBuild(Drawn(bend, new(36_000, 54_000)));
        game.Run(StepsToBuild);
        game.MustBuild(Drawn(new(29_000, 32_000), new(29_000, 54_000)));
        var plan = Drawn(bend, new(36_000, 12_000));
        Assert.True(RoadPlanLimits.IsConfirmable(game.Preview(plan)));

        Assert.True(game.Build(plan).Applied);
    }

    private static int[] GroundOnceBuilt(RoadPlan[] roads)
    {
        var game = new CutUnfinishedRoadGame(Southwards);
        Array.ForEach(roads, road => game.MustBuild(road));
        game.Run(StepsToBuild);
        Assert.All(game.Live, section => Assert.Equal(RoadSectionState.Built, section.Condition.State));

        return [.. Enumerable.Range(0, Side * Side).Select(cell => game.LevelOf(new(cell)))];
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
