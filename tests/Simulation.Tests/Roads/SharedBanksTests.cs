using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Simulation.Tests.Roads.CutUnfinishedRoadGame;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>
/// Stories herramientas-de-trazado 114 and 121 to 123: what the orders of the roads share, their banks, platforms and nodes,
/// when a road joins them or one of them is cut, moved or taken away; over the mounted game of 114.
/// </summary>
public sealed class SharedBanksTests
{
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100_000;
    private const int Grade = Ground - (Metre / 10);
    private const int RoadZ = 32_000;
    // `junction_ramp_m`, and a cell for the banks beside the ramp.
    private const int RampReachMm = 8_000 + (2 * GridResolve.CellSizeMm);

    private const int StepsToBuild = 10;

    private static readonly Mm2 West = new(12_000, RoadZ);
    private static readonly Mm2 Middle = new(34_000, RoadZ);
    private static readonly Mm2 East = new(56_000, RoadZ);

    // A mound of 2.5 m over the node both sections of the road share.
    private static readonly Func<int, int, int> Mound = (x, _) => x is > 28_000 and < 40_000 ? 5 * Metre / 2 : 0;

    // One in ten eastwards and one in twenty southwards.
    private static readonly Func<int, int, int> Hillside = (x, z) => x + (z / 2);

    // CA-H114-2 with a road of two sections: the later one leaves to the first the banks both reach, so that whoever
    // takes over the first has to make them.
    [Theory]
    [InlineData(18_000)]
    [InlineData(50_000)]
    public void Build_AcrossASectionThatSharesBanksWithTheNext_LeavesTheWholeRoadAtTheSameLevels(int crossingX)
    {
        var game = new CutUnfinishedRoadGame(Mound);
        var road = new RoadId(game.MustBuild(Bent(West, Middle, East)).ResultValue);
        var before = game.LevelsOf(road);
        Assert.Contains(before, target => Math.Abs(CentreOf(target.Cell).Z - RoadZ) > Width / 2);
        var plan = Graded(new(crossingX, 14_000), new(crossingX, 50_000), Grade);
        var platform = Assert.Single(game.Surface(plan).Platforms).Cells;

        game.MustBuild(plan);

        AssertSameOutside(platform, before, game.LevelsOf(road));
    }

    // CA-H114-2 with the platform of a junction: a road across a built one has its platform and the banks of it, which are
    // not levels it was asked for either. The mounds are where they grew, or where the parts could not be ordered.
    [Theory]
    [InlineData(2_589, 30_511, 30_569, 8_744, 22_730)]
    [InlineData(-11_028, 28_412, 30_441, 7_664, 36_872)]
    public void Build_AcrossARoadWithAPlatform_LeavesItAtTheSameLevels(int east, int moundX, int moundZ, int radius, int height) =>
        AssertACutLeavesTheSameLevels(new(new(moundX, moundZ), radius, height), east, 1_500);

    // CA-H114-2, for roads at many angles and mounds on the junction or beside it.
    [Fact]
    public void Build_AcrossRoadsWithPlatformsAndBanks_LeavesThemAtTheSameLevels()
    {
        const int Trials = 60;
        var random = new Random(9);
        var cuts = 0;
        for (var trial = 0; trial < Trials; trial++)
        {
            var mound = new RoundMound(
                new(random.Next(25_000, 38_000), random.Next(24_000, 31_000)), random.Next(3_000, 9_000), random.Next(20_000, 50_000));

            cuts += AssertACutLeavesTheSameLevels(mound, random.Next(-14_000, 14_000), random.Next(1_500, 4_001)) ? 1 : 0;
        }

        Assert.InRange(cuts, Trials / 2, Trials);
    }

    // CA-H121-1: at a corner of two roads there is no platform, and their strips share cells past half the widest road.
    [Fact]
    public void Build_AtARightAngleFromTheEndOfARoadNotStarted_IsBuiltWhereverTheNodeIsInItsCell()
    {
        const int Trials = 60;
        var random = new Random(121);
        for (var trial = 0; trial < Trials; trial++)
        {
            var (east, south) = (random.Next(-100, 101), random.Next(-100, 101));
            var game = new CutUnfinishedRoadGame((x, z) => (int)(((long)x * east / 100) + ((long)z * south / 100)));
            var corner = new Mm2(random.Next(38_000, 40_000), random.Next(31_000, 33_000));
            game.Lay(Along(new(12_000, corner.Z), corner));

            game.MustBuild(Along(corner, new(corner.X, 50_000)));
            game.Run(StepsToBuild);

            Assert.All(game.Live, section => Assert.Equal(RoadSectionState.Built, section.Condition.State));
        }
    }

    // CA-H121-1, from the node a cut adds: the platform of the cut goes past half the widest road.
    [Fact]
    public void Build_FromTheNodeThatSplitARoadNotStarted_IsBuilt()
    {
        var game = new CutUnfinishedRoadGame(Hillside);
        var first = game.Lay(Along(West, East));
        game.MustBuild(Along(new(31_300, 14_000), new(31_300, RoadZ)));
        var node = game.PartsOf(first)[0].End;

        game.MustBuild(Along(game.Network.Node(node).Position, new(45_000, 46_000)));

        Assert.Equal(4, game.Live.Count(section => section.Start == node || section.End == node));
    }

    // CA-H121-2
    [Fact]
    public void Preview_OfARoadFromTheEndOfAnotherOverACapture_GivesTheFingerprintOfTheState()
    {
        var game = new CutUnfinishedRoadGame(Hillside);
        var corner = new Mm2(38_964, 31_305);
        game.Lay(Along(new(12_000, corner.Z), corner));
        game.Run(1);
        var plan = Along(corner, new(corner.X, 50_000));

        var seen = game.PreviewOverACapture(plan).Fingerprint();

        Assert.Equal(game.Preview(plan).Fingerprint(), seen);
        Assert.True(game.Send(plan, seen).Applied);
    }

    // CA-H122-1 and 2: the ground ends as if the road had been drawn there from the start, with the banks the section that
    // stays had left to the one that is moved.
    [Theory]
    [InlineData(true, 26_000)]
    [InlineData(true, 40_000)]
    [InlineData(false, 26_000)]
    [InlineData(false, 40_000)]
    public void Move_TheEndOfARoadNotStarted_LeavesTheLevelsOfTheRoadDrawnThere(bool movesTheFirst, int z)
    {
        var game = new CutUnfinishedRoadGame(Mound);
        var road = new RoadId(game.MustBuild(Bent(West, Middle, East)).ResultValue);
        var (old, moved) = movesTheFirst ? (West, new Mm2(West.X, z)) : (East, new Mm2(East.X, z));

        var outcome = game.Move(game.NodeAt(old), moved);

        Assert.True(outcome.Applied, $"rejected: {outcome.Reason.Id}");
        var drawn = new CutUnfinishedRoadGame(Mound);
        var same = new RoadId(drawn.MustBuild(movesTheFirst ? Bent(moved, Middle, East) : Bent(West, Middle, moved)).ResultValue);
        Assert.Equal(drawn.LevelsOf(same), game.LevelsOf(road));
    }

    // CA-H122-3: two roads at the node, whose new sections share it.
    [Fact]
    public void Move_ANodeOfTwoRoadsNotStarted_IsAppliedWhenThePreviewAcceptsItAndBuilt()
    {
        const int Trials = 60;
        var random = new Random(122);
        var moves = 0;
        for (var trial = 0; trial < Trials; trial++)
        {
            var (east, south) = (random.Next(-100, 101), random.Next(-100, 101));
            var game = new CutUnfinishedRoadGame((x, z) => (int)(((long)x * east / 100) + ((long)z * south / 100)));
            var corner = new Mm2(random.Next(38_000, 40_000), random.Next(31_000, 33_000));
            game.Lay(Along(new(12_000, corner.Z), corner));
            game.MustBuild(Along(corner, new(corner.X, 50_000)));
            var (node, to) = (game.NodeAt(corner), new Mm2(corner.X + random.Next(-6_000, 6_001), corner.Z + random.Next(-6_000, 6_001)));
            var isConfirmable = RoadPlanLimits.IsConfirmable(game.PreviewMove(node, to));
            var before = game.Hash();

            var outcome = game.Move(node, to);

            Assert.True(isConfirmable == outcome.Applied, $"trial {trial}: slopes {east} and {south}, {corner} to {to}: {outcome.Reason.Id}");
            Assert.True(outcome.Applied || before == game.Hash());
            moves += outcome.Applied ? 1 : 0;
            game.Run(StepsToBuild);
            Assert.All(game.Live, section => Assert.Equal(RoadSectionState.Built, section.Condition.State));
        }

        Assert.InRange(moves, Trials * 3 / 4, Trials);
    }

    // CA-H122-4: replacing works that have begun waits for the closing the new ones absorb (story 118).
    [Fact]
    public void Move_TheEndOfARoadWhoseOrderHasBegun_IsRejectedAndNothingChanges()
    {
        var game = new CutUnfinishedRoadGame(Mound);
        var first = game.Lay(Graded(West, Middle, Grade));
        Assert.True(game.Orders.TryMove(Assert.NotNull(game.Network.WorkOrderOf(first)), WorkOrderState.Started));
        var before = game.Hash();

        var outcome = game.Move(game.NodeAt(West), new(West.X, 26_000));

        Assert.False(outcome.Applied);
        Assert.Equal(EditRoadRejections.NotBuildable, outcome.Reason);
        Assert.Equal(before, game.Hash());
    }

    // CA-H123-1: the ground ends as if only what is left had been drawn.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Delete_ASectionThatSharedBanksWithTheNext_LeavesTheLevelsOfTheNextAlone(bool deletesTheFirst)
    {
        var game = new CutUnfinishedRoadGame(Mound);
        var road = new RoadId(game.MustBuild(Bent(West, Middle, East)).ResultValue);
        var ends = game.Live.ToList();

        Assert.True(game.Delete(ends[deletesTheFirst ? 0 : 1].Id).Applied);

        var alone = new CutUnfinishedRoadGame(Mound);
        var left = new RoadId(alone.MustBuild(deletesTheFirst ? Bent(Middle, East) : Bent(West, Middle)).ResultValue);
        Assert.Equal(alone.LevelsOf(left), game.LevelsOf(road));
    }

    // CA-H123-2: at a node, two roads leave banks to each other as well. Narrow and shallow, or they would tread on the
    // other one past the node.
    [Fact]
    public void Cancel_ARoadThatSharedBanksWithAnother_LeavesTheLevelsOfTheOtherAlone()
    {
        static int Low(int x, int z) => Mound(x, z) == 0 ? 0 : 2 * Metre / 5;
        var node = new Mm2(33_000, 31_000);
        var next = Graded(node, new(55_000, node.Z), Grade, 1_500);
        var alone = new CutUnfinishedRoadGame(Low);
        var expected = alone.LevelsOf(new(alone.MustBuild(next).ResultValue));
        var game = new CutUnfinishedRoadGame(Low);
        var first = new RoadId(game.MustBuild(Graded(new(11_000, node.Z), node, Grade, 1_500)).ResultValue);
        var second = new RoadId(game.MustBuild(next).ResultValue);
        Assert.NotEqual(expected, game.LevelsOf(second));

        Assert.True(game.Cancel(first).Applied);

        Assert.Equal(expected, game.LevelsOf(second));
    }

    // CA-H123-3: an order that had left nothing to the one given up keeps its own.
    [Fact]
    public void Delete_ASectionThatMadeNoBanksForTheNext_KeepsTheOrderOfTheNext()
    {
        var game = new CutUnfinishedRoadGame(Mound);
        game.MustBuild(Bent(West, Middle, East));
        var sections = game.Live.ToList();
        var order = game.Network.WorkOrderOf(sections[0].Id);

        Assert.True(game.Delete(sections[1].Id).Applied);

        Assert.Equal(order, game.Network.WorkOrderOf(sections[0].Id));
    }

    // CA-H122-2, with the section that is moved gone round the node, away from the banks it made for the other.
    [Fact]
    public void Move_TheEndOfARoadToTheOtherSideOfItsNode_LeavesTheLevelsOfTheRoadDrawnThere()
    {
        var game = new CutUnfinishedRoadGame(Mound);
        var road = new RoadId(game.MustBuild(Bent(West, Middle, East)).ResultValue);
        var moved = new Mm2(44_000, 54_000);

        var outcome = game.Move(game.NodeAt(West), moved);

        Assert.True(outcome.Applied, $"rejected: {outcome.Reason.Id}");
        var drawn = new CutUnfinishedRoadGame(Mound);
        var same = new RoadId(drawn.MustBuild(Bent(moved, Middle, East)).ResultValue);
        Assert.Equal(drawn.LevelsOf(same), game.LevelsOf(road));
    }

    // A built road from west to east, another across it that is not begun, and a third one that cuts that far from the
    // junction. Returns whether the preview let it.
    private static bool AssertACutLeavesTheSameLevels(RoundMound mound, int east, int width)
    {
        var game = new CutUnfinishedRoadGame(mound.LiftAt);
        game.MustBuild(Graded(new(8_000, RoadZ), new(56_000, RoadZ), Ground, 1_500));
        game.Run(StepsToBuild);
        Assert.All(game.Live, section => Assert.Equal(RoadSectionState.Built, section.Condition.State));
        var road = new RoadId(game.MustBuild(
            Graded(new(31_300 + east, 8_000), new(31_300 - (east * 4 / 5), 51_000), Ground, width)).ResultValue);
        var before = game.LevelsOf(road);
        var plan = Graded(new(10_000, 14_000), new(54_000, 14_000), Ground);
        if (!RoadPlanLimits.IsConfirmable(game.Preview(plan)))
        {
            return false;
        }

        var platforms = game.Surface(plan).Platforms.SelectMany(platform => platform.Cells).ToList();
        game.MustBuild(plan);

        // The parts take a ramp to the new platform (CA-H129-1), so they are only the same past it.
        var ramps = before.Concat(game.LevelsOf(road)).Select(target => target.Cell)
            .Where(cell => platforms.Exists(laid =>
                RoadPlanTopology.SquaredDistance(CentreOf(laid), CentreOf(cell)) <= (long)RampReachMm * RampReachMm));
        AssertSameOutside(platforms.Concat(ramps), before, game.LevelsOf(road));
        return true;
    }

    private static RoadPlan Bent(params Mm2[] nodes) => new(
        [.. nodes.Zip(nodes.Skip(1), (start, end) => Graded(start, end, Grade).Sections[0])]);

    private static void AssertSameOutside(IEnumerable<CellIndex> platforms, TargetCell[] before, TargetCell[] after)
    {
        var laid = platforms.ToHashSet();

        Assert.Equal(before.Where(target => !laid.Contains(target.Cell)), after.Where(target => !laid.Contains(target.Cell)));
    }

    private readonly record struct RoundMound(Mm2 Centre, int RadiusMm, int Height)
    {
        public int LiftAt(int x, int z) =>
            RoadPlanTopology.SquaredDistance(new(x, z), Centre) < (long)RadiusMm * RadiusMm ? Height : 0;
    }
}
