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
/// Stories herramientas-de-trazado 124 and 125: every road at a node, begun or not, ends at the level of its platform, when a
/// command makes the junction, changes it or undoes it; over the mounted game of 114.
/// </summary>
public sealed class NodePlatformTests
{
    private const int StepsToBuild = 10;

    private static readonly Mm2 West = new(12_000, 32_000);
    private static readonly Mm2 Node = new(32_500, 32_300);
    private static readonly Mm2 East = new(54_000, 32_000);
    private static readonly Mm2 South = new(33_000, 54_000);

    // One in ten southwards: a road along x is level across, and the platform follows the slope.
    private static readonly Func<int, int, int> Southwards = (_, z) => z;

    // CA-H124-1
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Build_FromANodeOfRoadsNotStarted_LeavesThePlatformOnItsPlane(bool isOneRoad)
    {
        var game = new CutUnfinishedRoadGame(Southwards);
        LayAlong(game, isOneRoad);
        var plan = Along(Node, South);
        var platform = Assert.Single(game.Surface(plan).Platforms);

        game.MustBuild(plan);

        AssertBuiltOnItsPlane(game, platform);
    }

    // CA-H124-2: the parts of an old road have orders later than that of the new one.
    [Fact]
    public void Build_AcrossARoadFarFromItsJunction_LeavesThePlatformOnItsPlane()
    {
        var game = new CutUnfinishedRoadGame(Southwards);
        LayAlong(game, isOneRoad: true);
        var plan = Along(Node, South);
        var platform = Assert.Single(game.Surface(plan).Platforms);
        game.MustBuild(plan);

        game.MustBuild(Along(new(20_000, 14_000), new(20_000, 50_000)));

        AssertBuiltOnItsPlane(game, platform);
    }

    // CA-H124-3: whatever the preview accepts is applied, and the platform is on its plane.
    [Fact]
    public void Build_FromNodesOnManySlopes_AppliesWhatThePreviewAcceptsWithThePlatformOnItsPlane()
    {
        const int Trials = 60;
        var random = new Random(124);
        var joined = 0;
        for (var trial = 0; trial < Trials; trial++)
        {
            var (east, south) = (random.Next(-100, 101), random.Next(-100, 101));
            var game = new CutUnfinishedRoadGame((x, z) => (int)(((long)x * east / 100) + ((long)z * south / 100)));
            LayAlong(game, isOneRoad: trial % 2 == 0);
            var plan = Along(Node, new(random.Next(18_000, 48_001), 54_000), random.Next(1_500, 4_001));
            var isConfirmable = RoadPlanLimits.IsConfirmable(game.Preview(plan));
            var platforms = game.Surface(plan).Platforms;
            var before = game.Hash();

            var outcome = game.Build(plan);

            var described = $"trial {trial}: slopes {east} and {south}: {outcome.Reason.Id}";
            Assert.True(isConfirmable == outcome.Applied, described);
            Assert.True(outcome.Applied || before == game.Hash(), described);
            if (outcome.Applied)
            {
                joined++;
                AssertBuiltOnItsPlane(game, Assert.Single(platforms));
            }
        }

        Assert.InRange(joined, Trials * 3 / 4, Trials);
    }

    // CA-H124-3: the first road to ask lays the whole platform, and nothing is left for the order of the second.
    [Fact]
    public void Build_WhereARoadOnlyChangedTheGroundUnderThePlatform_LeavesItWithNothingToWaitFor()
    {
        var game = new CutUnfinishedRoadGame((x, z) => x is > 28_000 and < 32_000 && z is > 30_000 and < 32_000 ? 100 : 0);
        LayAlong(game, isOneRoad: false);
        Assert.All(game.Live, section => Assert.NotNull(game.Network.WorkOrderOf(section.Id)));

        game.MustBuild(Along(Node, South));
        game.Run(StepsToBuild);

        Assert.All(game.Live, section => Assert.Equal(RoadSectionState.Built, section.Condition.State));
    }

    // CA-H124-4: a preview over what was published says the same as one over the state.
    [Fact]
    public void Preview_FromANodeOfRoadsNotStartedOverACapture_GivesTheFingerprintOfTheState()
    {
        var game = new CutUnfinishedRoadGame(Southwards);
        LayAlong(game, isOneRoad: false);
        game.Run(1);
        var plan = Along(Node, South);

        var seen = game.PreviewOverACapture(plan).Fingerprint();

        Assert.Equal(game.Preview(plan).Fingerprint(), seen);
        Assert.True(game.Send(plan, seen).Applied);
    }

    // CA-H124-5: the road that is moved changes the platform at its other end.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Move_TheFarEndOfARoadOfAJunction_LeavesThePlatformOnItsPlane(bool isOneRoad)
    {
        var moved = new Mm2(47_000, 50_000);
        var drawn = new CutUnfinishedRoadGame(Southwards);
        LayAlong(drawn, isOneRoad);
        var platform = Assert.Single(drawn.Surface(Along(Node, moved)).Platforms);
        var game = new CutUnfinishedRoadGame(Southwards);
        LayAlong(game, isOneRoad);
        game.MustBuild(Along(Node, South));

        var outcome = game.Move(game.NodeAt(South), moved);

        Assert.True(outcome.Applied, $"rejected: {outcome.Reason.Id}");
        AssertBuiltOnItsPlane(game, platform);
    }

    // CA-H124-6
    [Fact]
    public void Move_TheFarEndOfARoadOfAJunctionOnManySlopes_AppliesWhatThePreviewAcceptsWithThePlatformOnItsPlane()
    {
        const int Trials = 60;
        var random = new Random(1_246);
        var moves = 0;
        for (var trial = 0; trial < Trials; trial++)
        {
            var (east, south) = (random.Next(-100, 101), random.Next(-100, 101));
            int Slope(int x, int z) => (int)(((long)x * east / 100) + ((long)z * south / 100));
            var isOneRoad = trial % 2 == 0;
            var moved = new Mm2(random.Next(18_000, 48_001), random.Next(46_000, 58_001));
            var game = new CutUnfinishedRoadGame(Slope);
            LayAlong(game, isOneRoad);
            if (!game.Build(Along(Node, South)).Applied)
            {
                continue;
            }

            var isConfirmable = RoadPlanLimits.IsConfirmable(game.PreviewMove(game.NodeAt(South), moved));
            var outcome = game.Move(game.NodeAt(South), moved);

            Assert.True(isConfirmable == outcome.Applied, $"trial {trial}: slopes {east} and {south}, to {moved}: {outcome.Reason.Id}");
            if (outcome.Applied)
            {
                moves++;
                var drawn = new CutUnfinishedRoadGame(Slope);
                LayAlong(drawn, isOneRoad);
                AssertBuiltOnItsPlane(game, Assert.Single(drawn.Surface(Along(Node, moved)).Platforms));
            }
        }

        Assert.InRange(moves, Trials * 3 / 4, Trials);
    }

    // CA-H125-1: two roads left at a node are a bend, with no platform.
    [Theory]
    [InlineData(Removal.Delete)]
    [InlineData(Removal.Cancel)]
    [InlineData(Removal.Dismantle)]
    public void Remove_TheThirdRoadOfAJunction_LeavesTheLevelsOfTheOthersAlone(Removal removal)
    {
        var alone = new CutUnfinishedRoadGame(Southwards);
        LayAlong(alone, isOneRoad: true);
        var game = new CutUnfinishedRoadGame(Southwards);
        LayAlong(game, isOneRoad: true);
        var third = game.Lay(Along(Node, South));

        Remove(game, third, removal);

        Assert.Equal(LevelsOf(alone), LevelsOf(game));
    }

    // CA-H125-2: the parts of a road that was cut, once the one that cut it goes.
    [Fact]
    public void Cancel_ARoadThatCutAnother_LeavesTheLevelsOfTheOtherAlone()
    {
        var alone = new CutUnfinishedRoadGame(Southwards);
        alone.Lay(Along(West, new(54_000, West.Z)));
        var game = new CutUnfinishedRoadGame(Southwards);
        game.Lay(Along(West, new(54_000, West.Z)));
        var across = new RoadId(game.MustBuild(Along(new(31_300, 14_000), new(31_300, 50_000))).ResultValue);

        Assert.True(game.Cancel(across).Applied);

        Assert.Equal(LevelsOf(alone), LevelsOf(game));
    }

    // CA-H125-3: at many slopes, and with the two that are left of one road or of two.
    [Fact]
    public void Remove_TheThirdRoadOfAJunctionOnManySlopes_LeavesTheLevelsOfTheOthersAlone()
    {
        const int Trials = 60;
        var random = new Random(125);
        for (var trial = 0; trial < Trials; trial++)
        {
            var (east, south) = (random.Next(-100, 101), random.Next(-100, 101));
            int Slope(int x, int z) => (int)(((long)x * east / 100) + ((long)z * south / 100));
            var isOneRoad = trial % 2 == 0;
            var alone = new CutUnfinishedRoadGame(Slope);
            LayAlong(alone, isOneRoad);
            var game = new CutUnfinishedRoadGame(Slope);
            LayAlong(game, isOneRoad);
            if (game.Build(Along(Node, new(random.Next(18_000, 48_001), 54_000))).Applied)
            {
                Remove(game, game.Live.Last().Id, (Removal)(trial % 3));
            }

            Assert.Equal(LevelsOf(alone), LevelsOf(game));
        }
    }

    // CA-H125-4: three of four roads are still a junction, with a platform of its own.
    [Fact]
    public void Delete_TheFourthRoadOfAJunction_LeavesThePlatformOfTheOtherThree()
    {
        var alone = new CutUnfinishedRoadGame(Southwards);
        LayAlong(alone, isOneRoad: true);
        var plan = Along(Node, South);
        var platform = Assert.Single(alone.Surface(plan).Platforms);
        var game = new CutUnfinishedRoadGame(Southwards);
        LayAlong(game, isOneRoad: true);
        game.MustBuild(plan);
        var fourth = game.Lay(Along(Node, new(32_000, 12_000)));

        Remove(game, fourth, Removal.Delete);

        AssertBuiltOnItsPlane(game, platform);
        Assert.DoesNotContain(LevelsOf(game), target => CentreOf(target.Cell).Z < Node.Z - Width);
    }

    // CA-H128-1: over a finished road the platform has banks, which the orders of both roads would make.
    [Fact]
    public void Build_OppositeARoadNotStartedThatLeavesAFinishedOne_LeavesTheGroundOfBothDrawnAtOnce()
    {
        var (north, south) = (new Mm2(29_000, 12_000), new Mm2(29_000, 54_000));
        var atOnce = WithAFinishedRoad();
        atOnce.MustBuild(Along(south, north));
        atOnce.Run(StepsToBuild);
        var game = WithAFinishedRoad();
        game.MustBuild(Along(new(29_000, West.Z), south));

        game.MustBuild(Along(new(29_000, West.Z), north));

        game.Run(StepsToBuild);
        Assert.All(game.Live, section => Assert.Equal(RoadSectionState.Built, section.Condition.State));
        Assert.Equal(GroundOf(atOnce), GroundOf(game));
    }

    private static CutUnfinishedRoadGame WithAFinishedRoad()
    {
        var game = new CutUnfinishedRoadGame(Southwards);
        game.MustBuild(Along(West, new(East.X, West.Z)));
        game.Run(StepsToBuild);
        return game;
    }

    private static int[] GroundOf(CutUnfinishedRoadGame game) =>
        [.. Enumerable.Range(0, Side * Side).Select(cell => game.LevelOf(new(cell)))];

    private static void LayAlong(CutUnfinishedRoadGame game, bool isOneRoad)
    {
        var (first, second) = (Along(West, Node), Along(Node, East));
        if (isOneRoad)
        {
            game.MustBuild(new([.. first.Sections, .. second.Sections]));
            return;
        }

        game.MustBuild(first);
        game.MustBuild(second);
    }

    // Where two orders change a cell the later one prevails.
    private static TargetCell[] LevelsOf(CutUnfinishedRoadGame game) =>
    [
        .. game.Live.Select(section => section.Road).Distinct()
            .SelectMany(game.LevelsOf)
            .OrderBy(target => target.Cell.Value),
    ];

    private static void AssertBuiltOnItsPlane(CutUnfinishedRoadGame game, JunctionPlatform platform)
    {
        game.Run(StepsToBuild);

        Assert.All(game.Live, section => Assert.Equal(RoadSectionState.Built, section.Condition.State));
        Assert.All(platform.Cells, cell => Assert.Equal(
            platform.Plane.HeightAt(CentreOf(cell)), game.LevelOf(cell)));
    }

    private static void Remove(CutUnfinishedRoadGame game, RoadSectionId section, Removal removal)
    {
        var road = game.Network.Section(section).Road;
        var outcome = removal switch
        {
            Removal.Delete => game.Delete(section),
            Removal.Cancel => game.Cancel(road),
            _ => game.Dismantle(road),
        };
        Assert.True(outcome.Applied, $"rejected: {outcome.Reason.Id}");
    }

    public enum Removal
    {
        Delete,
        Cancel,
        Dismantle,
    }
}
