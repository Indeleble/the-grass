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

/// <summary>Story herramientas-de-trazado 137: what the sections that go in one command leave to their neighbours, over the
/// mounted game of 114.</summary>
public sealed class DeleteSegmentsNeighboursTests
{
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100_000;
    private const int Grade = Ground - (Metre / 10);
    private const int RoadZ = 32_000;
    private const int StepsToBuild = 10;
    private const int StepsAfter = 5;

    private static readonly Mm2 Node = new(32_500, 32_300);

    private static readonly Mm2[] Ends =
        [new(12_000, 32_000), new(54_000, 32_000), new(33_000, 54_000), new(32_000, 12_000)];

    private static readonly Mm2[] Along =
        [new(8_000, RoadZ), new(24_000, RoadZ), new(40_000, RoadZ), new(56_000, RoadZ)];

    // One in ten eastwards and one in twenty southwards.
    private static readonly Func<int, int, int> Hillside = (x, z) => x + (z / 2);

    // A mound of 2.5 m over each of the two nodes the middle section of the road shares.
    private static readonly Func<int, int, int> Mounds =
        (x, _) => x is (> 18_000 and < 30_000) or (> 34_000 and < 46_000) ? 5 * Metre / 2 : 0;

    // CA-H137-1: one by one, the road that stays would ask again each time.
    [Fact]
    public void DeleteSegments_ThreeOfAJunction_TheOneThatStaysAsksAgainOnce()
    {
        var (game, sections) = Junction();

        AssertAskAgainOnce(game, sections[..3], sections[3]);

        var alone = new CutUnfinishedRoadGame(Hillside);
        var road = game.Network.Section(sections[3]).Road;
        Assert.Equal(alone.LevelsOf(alone.Network.Section(alone.Lay(PlanOf(3))).Road), game.LevelsOf(road));
    }

    // CA-H137-1: laying them together and then one by one would make each ask twice.
    [Fact]
    public void DeleteSegments_TwoOfAJunction_EachOfTheTwoThatStayAsksAgainOnce()
    {
        var (game, sections) = Junction();

        AssertAskAgainOnce(game, sections[..2], sections[2..]);
    }

    // CA-H137-1, with the banks of the road between two that go.
    [Fact]
    public void DeleteSegments_BothSidesOfASectionThatSharesBanks_TheSectionAsksAgainOnce()
    {
        var game = new CutUnfinishedRoadGame(Mounds);
        var road = new RoadId(game.MustBuild(Bent(Along)).ResultValue);
        var sections = game.Live.Select(section => section.Id).ToList();

        AssertAskAgainOnce(game, [sections[0], sections[2]], sections[1]);

        var alone = new CutUnfinishedRoadGame(Mounds);
        var left = new RoadId(alone.MustBuild(Bent(Along[1..3])).ResultValue);
        Assert.Equal(alone.LevelsOf(left), game.LevelsOf(road));
    }

    // CA-H137-3
    [Fact]
    public void DeleteSegments_OneBeingReplaced_GivesTheSameHashWithItsNewWorksAndWithoutThem()
    {
        ulong HashAfter(bool listsTheWorks)
        {
            var game = new CutUnfinishedRoadGame(Hillside);
            var old = game.Lay(PlanOf(0));
            game.Run(StepsToBuild);
            Assert.True(game.Move(game.NodeAt(Ends[0]), new(12_000, 38_000)).Applied);
            var works = game.Network.ReplacementOf(old)!.Value;

            Assert.True((listsTheWorks ? game.Delete(old, works) : game.Delete([old])).Applied);

            Assert.Equal(RoadSectionState.Dismantled, game.StateOf(old));
            Assert.Equal(RoadSectionState.Cancelled, game.StateOf(works));
            return game.Hash();
        }

        Assert.Equal(HashAfter(listsTheWorks: false), HashAfter(listsTheWorks: true));
    }

    // CA-H137-5
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void DeleteSegments_OfOneThatSharesBanks_IsTheSameAsDeleteSegment(int which)
    {
        var (one, list) = (new CutUnfinishedRoadGame(Mounds), new CutUnfinishedRoadGame(Mounds));
        one.MustBuild(Bent(Along));
        list.MustBuild(Bent(Along));
        var section = one.Live.ElementAt(which).Id;

        Assert.True(one.Delete(section).Applied);
        Assert.True(list.Delete([section]).Applied);

        Assert.Equal(one.Hash(), list.Hash());
    }

    // CA-H137-7
    [Fact]
    public void DeleteSegments_RepeatedOrSavedAndLoaded_GivesTheSameHash()
    {
        var (played, sections) = Junction();
        var (again, _) = Junction();
        var loadedBefore = Junction().Game.SavedAndLoaded();
        foreach (var game in new[] { played, again, loadedBefore })
        {
            Assert.True(game.Delete(sections[..3]).Applied);
            Assert.Equal(sections[3], Assert.Single(game.Live).Id);
        }

        var loadedAfter = played.SavedAndLoaded();
        CutUnfinishedRoadGame[] games = [played, again, loadedBefore, loadedAfter];
        Array.ForEach(games, game => game.Run(StepsAfter));

        Assert.All(games, game => Assert.Equal(played.Hash(), game.Hash()));
    }

    private static void AssertAskAgainOnce(
        CutUnfinishedRoadGame game, RoadSectionId[] leaving, params RoadSectionId[] stay)
    {
        var before = game.Orders.Count;
        var orders = leaving.Concat(stay).Select(id => Assert.NotNull(game.Network.WorkOrderOf(id))).ToList();

        Assert.True(game.Delete(leaving).Applied);

        // The ones that go keep the order they had, cancelled; those created are one for each that stays.
        Assert.All(leaving, id => Assert.Equal(RoadSectionState.Cancelled, game.StateOf(id)));
        Assert.Equal(orders[..leaving.Length], leaving.Select(id => Assert.NotNull(game.Network.WorkOrderOf(id))));
        Assert.All(orders, order => Assert.Equal(WorkOrderState.Cancelled, game.OrderStateOf(order)));
        Assert.Equal(before + stay.Length, game.Orders.Count);
        Assert.All(stay, id => Assert.Equal(
            WorkOrderState.ConfirmedNotStarted, game.OrderStateOf(Assert.NotNull(game.Network.WorkOrderOf(id)))));
    }

    private static (CutUnfinishedRoadGame Game, RoadSectionId[] Sections) Junction()
    {
        var game = new CutUnfinishedRoadGame(Hillside);
        RoadSectionId[] sections = [.. Enumerable.Range(0, Ends.Length).Select(way => game.Lay(PlanOf(way)))];
        return (game, sections);
    }

    private static RoadPlan PlanOf(int way) => Sloped(Node, Ends[way], HeightAt(Node), HeightAt(Ends[way]));

    private static int HeightAt(Mm2 at) => Ground + Hillside(at.X, at.Z);

    private static RoadPlan Bent(IEnumerable<Mm2> nodes) => new(
        [.. nodes.Zip(nodes.Skip(1), (start, end) => Graded(start, end, Grade).Sections[0])]);
}
