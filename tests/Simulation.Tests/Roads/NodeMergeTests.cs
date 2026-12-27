using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>Story herramientas-de-trazado 143: when a branch goes, the two sections left at its node become one.</summary>
public sealed partial class NodeMergeTests
{
    private const int StepsToBuild = 10;
    private const int StepsAfter = 5;

    private static readonly Mm2 West = new(60_000, 100_000);
    private static readonly Mm2 Centre = new(100_000, 100_000);
    private static readonly Mm2 East = new(140_000, 100_000);

    // Of the mounted game, whose map is 64 m wide.
    private static readonly (Mm2 West, Mm2 Middle, Mm2 East, Mm2 South) Small =
        (new(8_000, 32_000), new(32_000, 32_000), new(56_000, 32_000), new(32_000, 54_000));

    public enum Edit
    {
        DeleteSegments,
        DeleteSegment,
        Dismantle,
        Cancel,
    }

    public enum Obstacle
    {
        Cut,
        BeingReplaced,
        Unfinished,
        Footbridges,
        OtherWidth,
        OtherProfile,
        Loop,
        SameOtherEnd,
        ThirdSection,
    }

    // CA-H143-1, 8 and 9, in the mounted game: the branch drawn by the player, finished or not.
    [Theory]
    [InlineData(Edit.DeleteSegments, true)]
    [InlineData(Edit.DeleteSegment, true)]
    [InlineData(Edit.Dismantle, true)]
    [InlineData(Edit.DeleteSegments, false)]
    [InlineData(Edit.DeleteSegment, false)]
    [InlineData(Edit.Dismantle, false)]
    [InlineData(Edit.Cancel, false)]
    public void TheBranchOfAT_Goes_AndTheRoadIsOneSectionAgain(Edit edit, bool isBranchBuilt)
    {
        var (game, original, branch) = MountedT(isBranchBuilt);
        var parts = game.PartsOf(original);
        Assert.Equal(2, parts.Count);
        var (ground, orders) = (LevelsOf(game), game.Orders.Count);

        Assert.True(Apply(game, edit, branch).Applied);

        var before = game.Network.Section(original);
        var merged = Assert.Single(game.Live);
        Assert.Equal(new RoadSectionCondition(RoadSectionState.Built, HasStarted: true, IsCut: false), merged.Condition);
        Assert.Equal(
            (before.Road, before.Start, before.End, before.TypeId, before.WidthMm, before.PlanMode, before.ProfileMode),
            (merged.Road, merged.Start, merged.End, merged.TypeId, merged.WidthMm, merged.PlanMode, merged.ProfileMode));
        Assert.Equal([Small.West, Small.Middle, Small.East], game.Network.Axis(merged.Id).ToArray());
        Assert.Null(game.Network.WorkOrderOf(merged.Id));
        Assert.All(parts, part => Assert.Equal(RoadSectionState.Replaced, game.StateOf(part.Id)));
        Assert.Equal(ground, LevelsOf(game));
        Assert.Equal(orders, game.Orders.Count);
    }

    // CA-H143-1: the node of a click is one more vertex of the road once nothing else ends there.
    [Fact]
    public void TheNodeOfAClick_IsMergedToo()
    {
        var game = new NodeMergeGame();
        var road = game.Network.AddRoad();
        var node = game.Node(Centre);
        var before = game.Add(game.Node(West), node, new(road));
        var after = game.Add(node, game.Node(East), new(road));
        var branch = game.Branch(node);

        game.Delete(branch);

        var merged = Assert.Single(game.Live);
        Assert.Equal((road, RoadSectionState.Built), (merged.Road, merged.Condition.State));
        Assert.Equal([West, Centre, East], game.AxisOf(merged.Id));
        Assert.Equal(0, game.BranchesAt(node));
        Assert.All([before, after], id => Assert.Equal(RoadSectionState.Replaced, game.Game.StateOf(id)));
    }

    // CA-H143-2: the way is that of the section of the lowest road or, in one road, of the lowest section.
    [Theory]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    public void SectionsDrawnTheOtherWayRound_GoTheWayOfTheLowest(bool endAtTheNode, bool isOneRoad, bool isBentTheLowest)
    {
        // An arc, a line to the node and a line on from it.
        var walk = new TangentWalk(60_000, 60_000, 0);
        var (arc, line, beyond) = (walk.Arc(20_000, 60), walk.Line(20_000), walk.Line(30_000));
        var bent = new Stroke([arc.Points[0], line.Points[0], line.Points[1]], [arc.Primitives[0], line.Primitives[0]]);
        var straight = Reversed(beyond);
        if (!endAtTheNode)
        {
            (bent, straight) = (Reversed(bent), Reversed(straight));
        }

        var game = new NodeMergeGame();
        var roads = new[] { game.Network.AddRoad(), game.Network.AddRoad() };
        var node = game.Node(line.Points[1].Position);
        var strokes = isBentTheLowest ? new[] { bent, straight } : [straight, bent];

        // With two roads the lowest one has the highest section, so that each rule is told from the other.
        var sections = (isOneRoad ? Enumerable.Range(0, 2) : Enumerable.Range(0, 2).Reverse())
            .Select(i => AddAt(game, node, strokes[i], roads[isOneRoad ? 0 : i], endAtTheNode)).ToList();
        var branch = game.Branch(node, (12_000, 0));

        game.Delete(branch);

        var merged = Assert.Single(game.Live);
        var lowest = strokes[0];
        var expected = endAtTheNode ? Joined(lowest, Reversed(strokes[1])) : Joined(Reversed(strokes[1]), lowest);
        Assert.Equal(expected.Points.ToArray(), merged.Stroke.Points.ToArray());
        Assert.Equal(expected.Primitives.ToArray(), merged.Stroke.Primitives.ToArray());
        Assert.Equal(roads[0], merged.Road);
        Assert.All(sections, id => Assert.Equal(RoadSectionState.Replaced, game.Game.StateOf(id)));
        Assert.Empty(game.Game.Orders.Created);
        Assert.Empty(game.Game.Orders.Cancelled);
    }

    // CA-H143-2: what the end of a drawn stroke said of the node does not outlive it.
    [Fact]
    public void ThePointOfTheNode_KeepsNeitherItsAnchorNorItsHeight()
    {
        var game = new NodeMergeGame();
        var node = game.Node(Centre);
        StrokePoint AtTheNode() => new(Centre, new Anchor(AnchorKind.Node, node.Value), NodeMergeGame.Ground);
        game.Add(game.Node(West), node, new(Stroke: new Stroke([new(West), AtTheNode()], [default(Primitive)])));
        game.Add(node, game.Node(East), new(Stroke: new Stroke([AtTheNode(), new(East)], [default(Primitive)])));

        game.Delete(game.Branch(node));

        Assert.Equal([new(West), new(Centre), new StrokePoint(East)], Assert.Single(game.Live).Stroke.Points.ToArray());
    }

    // CA-H143-3
    [Theory]
    [InlineData(Obstacle.Cut)]
    [InlineData(Obstacle.BeingReplaced)]
    [InlineData(Obstacle.Unfinished)]
    [InlineData(Obstacle.Footbridges)]
    [InlineData(Obstacle.OtherWidth)]
    [InlineData(Obstacle.OtherProfile)]
    [InlineData(Obstacle.Loop)]
    [InlineData(Obstacle.SameOtherEnd)]
    [InlineData(Obstacle.ThirdSection)]
    public void TwoSectionsThatAreNotAlike_KeepTheirNode(Obstacle obstacle)
    {
        var game = new NodeMergeGame();
        var node = game.Node(Centre);
        AddTwo(game, node, obstacle);
        var branch = game.Branch(node);
        var before = game.Live.Where(section => section.Id != branch).ToList();

        game.Delete(branch);

        Assert.Equal(before, game.Live);
    }

    // CA-H143-3, with a type that is no footbridge.
    [Fact]
    public void TwoTypes_KeepTheirNode()
    {
        var game = new CurveNodeGame();
        var node = game.Network.AddNode(Centre, NodeMergeGame.Ground);
        foreach (var (type, far) in new[] { (0, West), (1, East), (0, new Mm2(100_000, 120_000)) })
        {
            game.Network.AddSection(new(
                game.Network.AddRoad(), node, game.Network.AddNode(far, NodeMergeGame.Ground), type, EditRoadGame.Width,
                RoadPlanMode.Straight, RoadProfileMode.FollowTerrain, NodeMergeGame.Lines(Centre, far)));
        }

        game.FinishAll();
        var branch = game.Live.Last().Id;

        Assert.True(game.Delete(branch).Applied);

        Assert.Equal(2, game.Live.Count());
    }

    // CA-H143-3
    [Fact]
    public void AnotherSectionBetweenTheSameEnds_NeitherStopsTheMergeNorChanges()
    {
        var game = new NodeMergeGame();
        var (west, node, east) = (game.Node(West), game.Node(Centre), game.Node(East));
        var around = game.Add(west, east, new(Stroke: NodeMergeGame.Lines(West, new(100_000, 60_000), East)));
        game.Add(west, node);
        game.Add(node, east);
        var before = game.Game.HashOf(around);

        game.Delete(game.Branch(node));

        Assert.Equal(2, game.Live.Count);
        Assert.Equal(0, game.BranchesAt(node));
        Assert.Equal(before, game.Game.HashOf(around));
    }

    // CA-H143-5: the steepest ramp of a dirt road, 15°, on a slant that puts no cut on the grid.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void TeesOnASteepRamp_LeaveOneSection(int tees)
    {
        var (start, end) = (new Mm2(60_000, 100_000), new Mm2(97_111, 121_333));
        var length = Math.Sqrt(Math.Pow(end.X - start.X, 2) + Math.Pow(end.Z - start.Z, 2));
        var game = new NodeMergeGame();
        game.Add(
            game.Node(start), game.Node(end, NodeMergeGame.Ground + (int)(length * 10 * Math.Tan(Math.PI / 12))),
            new(ProfileMode: RoadProfileMode.FixedGrade));
        var branches = new[] { new Mm2(70_001, 105_750), new(83_457, 113_485) }.Take(tees).Select(at => game.Tee(at).Branch).ToList();

        branches.ForEach(branch => game.Delete(branch));

        var merged = Assert.Single(game.Live);
        Assert.Equal((start, end), (game.Network.Node(merged.Start).Position, game.Network.Node(merged.End).Position));
        Assert.Equal(RoadProfileMode.FixedGrade, merged.ProfileMode);
    }

    // CA-H143-5: 1 mm off the ramp at most, in tenths; following the terrain the height of the node says nothing.
    [Theory]
    [InlineData(RoadProfileMode.FixedGrade, 0, 1)]
    [InlineData(RoadProfileMode.FixedGrade, 10, 1)]
    [InlineData(RoadProfileMode.FixedGrade, -10, 1)]
    [InlineData(RoadProfileMode.FixedGrade, 11, 2)]
    [InlineData(RoadProfileMode.FixedGrade, -11, 2)]
    [InlineData(RoadProfileMode.FixedGrade, 20, 2)]
    [InlineData(RoadProfileMode.FollowTerrain, 5_000, 1)]
    public void TheHeightOfTheNode_MustBeThatOfTheRamp(RoadProfileMode profile, int offTenthMm, int sections)
    {
        const int Rise = 20_000;
        var game = new NodeMergeGame();

        // A quarter of the way, so that the ramp is told from the mean of its ends.
        var at = new Mm2(80_000, 100_000);
        var node = game.Node(at, NodeMergeGame.Ground + (Rise / 4) + offTenthMm);
        game.Add(game.Node(West), node, new(ProfileMode: profile));
        game.Add(node, game.Node(East, NodeMergeGame.Ground + Rise), new(ProfileMode: profile));

        game.Delete(game.Branch(node));

        Assert.Equal(sections, game.Live.Count);
    }

    // CA-H143-6
    [Fact]
    public void SectionsOfTwoRoads_BecomeOneOfTheLowest_AndTheRestOfEachStay()
    {
        var game = new NodeMergeGame();
        var (first, second) = (game.Network.AddRoad(), game.Network.AddRoad());
        var (west, node, east) = (game.Node(West), game.Node(Centre), game.Node(East));
        game.Add(node, east, new(second, PlanMode: RoadPlanMode.Freehand));
        game.Add(west, node, new(first, PlanMode: RoadPlanMode.Curve));
        var rest = new[]
        {
            game.Add(game.Node(new(60_000, 60_000)), west, new(first)),
            game.Add(east, game.Node(new(140_000, 60_000)), new(second)),
        };
        var before = rest.Select(game.Game.HashOf).ToList();

        game.Delete(game.Branch(node));

        var merged = Assert.Single(game.Live, section => !rest.Contains(section.Id));
        Assert.Equal((first, RoadPlanMode.Curve, west, east), (merged.Road, merged.PlanMode, merged.Start, merged.End));
        Assert.Equal(before, rest.Select(game.Game.HashOf));
    }

    // CA-H143-7: a slanted road, whose nodes are off its line by the rounding, and sections of one road or of three.
    // Both ends go one way: where they do not, the first of a pair is not that of the three, and its mode is gone with it.
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(0, 1, 2)]
    [InlineData(2, 0, 1)]
    [InlineData(1, 2, 0)]
    public void TwoTeesOfAStraight_LeaveTheSameSection_TogetherOrInEitherOrder(int first, int second, int third)
    {
        var points = new Mm2[] { new(60_000, 100_000), new(72_345, 107_099), new(75_001, 108_628), new(120_007, 134_503) };

        string LayoutAfter(Action<NodeMergeGame, RoadSectionId, RoadSectionId> delete)
        {
            var game = new NodeMergeGame();
            var roads = Enumerable.Range(0, 3).Select(_ => game.Network.AddRoad()).ToList();
            var nodes = points.Select(point => game.Node(point)).ToList();
            var modes = new[] { RoadPlanMode.Curve, RoadPlanMode.Straight, RoadPlanMode.Freehand };
            var owners = new[] { first, second, third };
            for (var i = 0; i < owners.Length; i++)
            {
                // The one in the middle goes the other way.
                var (from, to) = i == 1 ? (nodes[i + 1], nodes[i]) : (nodes[i], nodes[i + 1]);
                game.Add(from, to, new(roads[owners[i]], PlanMode: modes[i]));
            }

            var branches = nodes[1..3].Select(node => game.Branch(node)).ToList();
            delete(game, branches[0], branches[1]);

            Assert.Equal(points.Order(ByPlace), game.AxisOf(Assert.Single(game.Live).Id).Order(ByPlace));
            return game.Layout();
        }

        var together = LayoutAfter((game, one, other) => game.Delete(one, other));

        Assert.Equal(together, LayoutAfter((game, one, other) =>
        {
            game.Delete(one);
            game.Delete(other);
        }));
        Assert.Equal(together, LayoutAfter((game, one, other) =>
        {
            game.Delete(other);
            game.Delete(one);
        }));
    }

    // CA-H143-8 and 9: what is given back is not a branch that goes, so its nodes are not looked at.
    [Theory]
    [InlineData(Edit.DeleteSegments)]
    [InlineData(Edit.DeleteSegment)]
    [InlineData(Edit.Cancel)]
    public void TheNewWorksOfAMove_Go_AndTheOldSectionComesBackApart(Edit edit)
    {
        var game = new CutUnfinishedRoadGame((_, _) => 0);
        var first = game.Lay(CutUnfinishedRoadGame.Along(Small.West, Small.Middle));
        var second = game.Lay(CutUnfinishedRoadGame.Along(Small.Middle, Small.East));
        game.Run(StepsToBuild);
        Assert.True(game.Move(game.NodeAt(Small.East), new(54_000, 40_000)).Applied);
        var works = game.Network.ReplacementOf(second)!.Value;

        Assert.True(Apply(game, edit, works).Applied);

        Assert.Equal([first, second], game.Live.Select(section => section.Id));
        Assert.All(game.Live, section => Assert.Equal(RoadSectionState.Built, section.Condition.State));
    }

    // CA-H143-8
    [Fact]
    public void AMerge_RepeatedOrSavedAndLoaded_GivesTheSameHash()
    {
        var (played, _, branch) = MountedT(isBranchBuilt: true);
        var (again, _, _) = MountedT(isBranchBuilt: true);
        var loadedBefore = MountedT(isBranchBuilt: true).Game.SavedAndLoaded();
        foreach (var game in new[] { played, again, loadedBefore })
        {
            Assert.True(game.Delete([branch]).Applied);
            Assert.Single(game.Live);
        }

        CutUnfinishedRoadGame[] games = [played, again, loadedBefore, played.SavedAndLoaded()];
        Array.ForEach(games, game => game.Run(StepsAfter));

        Assert.All(games, game => Assert.Equal(played.Hash(), game.Hash()));
    }

    private static readonly Comparer<Mm2> ByPlace =
        Comparer<Mm2>.Create((one, other) => (one.X, one.Z).CompareTo((other.X, other.Z)));

    private static (CutUnfinishedRoadGame Game, RoadSectionId Original, RoadSectionId Branch) MountedT(bool isBranchBuilt)
    {
        var game = new CutUnfinishedRoadGame((_, _) => 0);
        var original = game.Lay(CutUnfinishedRoadGame.Along(Small.West, Small.East));
        game.Run(StepsToBuild);
        Assert.Equal(RoadSectionState.Built, game.StateOf(original));
        var branch = game.Lay(CutUnfinishedRoadGame.Along(Small.Middle, Small.South));
        if (isBranchBuilt)
        {
            game.Run(StepsToBuild);
        }

        Assert.Equal(isBranchBuilt, game.StateOf(branch) == RoadSectionState.Built);
        return (game, original, branch);
    }

    private static CommandOutcome Apply(CutUnfinishedRoadGame game, Edit edit, RoadSectionId section) => edit switch
    {
        Edit.DeleteSegments => game.Delete([section]),
        Edit.DeleteSegment => game.Delete(section),
        Edit.Dismantle => game.Dismantle(game.Network.Section(section).Road),
        _ => game.Cancel(game.Network.Section(section).Road),
    };

    private static int[] LevelsOf(CutUnfinishedRoadGame game) =>
        [.. Enumerable.Range(0, CutUnfinishedRoadGame.Side * CutUnfinishedRoadGame.Side).Select(cell => game.LevelOf(new CellIndex(cell)))];

    private static void AddTwo(NodeMergeGame game, RoadNodeId node, Obstacle obstacle)
    {
        var (west, east) = (game.Node(West), game.Node(East));
        game.Add(west, node, new(TypeId: obstacle == Obstacle.Footbridges ? EditRoadGame.FootbridgeType : 0));
        switch (obstacle)
        {
            case Obstacle.Unfinished:
                game.Game.UnderConstruction(node, east, out _);
                break;
            case Obstacle.Loop:
                game.Add(node, node, new(Stroke: NodeMergeGame.Lines(Centre, East, new(120_000, 80_000), Centre)));
                break;
            case Obstacle.SameOtherEnd:
                game.Add(node, west, new(Stroke: NodeMergeGame.Lines(Centre, East, new(100_000, 60_000), West)));
                break;
            default:
                var second = game.Add(node, east, new(
                    TypeId: obstacle == Obstacle.Footbridges ? EditRoadGame.FootbridgeType : 0,
                    WidthMm: obstacle == Obstacle.OtherWidth ? 3_000 : null,
                    ProfileMode: obstacle == Obstacle.OtherProfile ? RoadProfileMode.FixedGrade : default));
                Alter(game, node, second, obstacle);
                break;
        }
    }

    private static void Alter(NodeMergeGame game, RoadNodeId node, RoadSectionId second, Obstacle obstacle)
    {
        switch (obstacle)
        {
            case Obstacle.Cut:
                game.Network.Transition(second, RoadSectionState.Cut);
                break;
            case Obstacle.BeingReplaced:
                var works = game.Game.UnderConstruction(game.Node(new(60_000, 200_000)), game.Node(new(140_000, 200_000)), out _);
                game.Network.Replace(second, works);
                break;
            case Obstacle.ThirdSection:
                game.Branch(node, (0, -12_000));
                break;
            default:
                break;
        }
    }

    private static RoadSectionId AddAt(NodeMergeGame game, RoadNodeId node, Stroke stroke, RoadId road, bool endsThere)
    {
        var far = game.Node(stroke.Points[endsThere ? 0 : ^1].Position);

        return endsThere ? game.Add(far, node, new(road, stroke)) : game.Add(node, far, new(road, stroke));
    }

    private static Stroke Reversed(Stroke stroke) => new(
        [.. stroke.Points.ToArray().Reverse()],
        [.. stroke.Primitives.ToArray().Reverse().Select(primitive => new Primitive(-primitive.SagittaMm))]);

    private static Stroke Joined(Stroke first, Stroke second) => new(
        [.. first.Points, .. second.Points[1..]], [.. first.Primitives, .. second.Primitives]);
}
