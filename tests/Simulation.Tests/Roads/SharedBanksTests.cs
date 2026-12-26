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
/// Stories herramientas-de-trazado 114 and 121: the banks and platforms the sections of the roads share when one of
/// them gives up its order, over the mounted game of 114.
/// </summary>
public sealed class SharedBanksTests
{
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100_000;
    private const int Grade = Ground - (Metre / 10);
    private const int RoadZ = 32_000;
    private const int StepsToBuild = 10;

    private static readonly Mm2 West = new(12_000, RoadZ);
    private static readonly Mm2 Middle = new(34_000, RoadZ);
    private static readonly Mm2 East = new(56_000, RoadZ);

    // A mound of 2.5 m over the node both sections of the road share.
    private static readonly Func<int, int, int> Mound = (x, _) => x is > 28_000 and < 40_000 ? 5 * Metre / 2 : 0;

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

        AssertSameOutside(platforms, before, game.LevelsOf(road));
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
