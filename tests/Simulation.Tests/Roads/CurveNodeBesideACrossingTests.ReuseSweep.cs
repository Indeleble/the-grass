using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// CA-H079b5-7 (previa r868, H5): whatever a stroke does beside a built road, and wherever its nodes are, what is built
// of it is joined to what is reused of it.
public sealed partial class CurveNodeBesideACrossingTests
{
    private const int BesideMm = 6_000;
    private const int MinLineMm = 300;

    // The turn of the road of X in the middle of what goes beside it, when it has a node there.
    private const int BuiltNodeAfterXMm = 6_000;

    // Which of the swept plans were built joined before the story, on main at 1ef8ef2e: a bit for each, in their order.
    private const int SweptBefore = 4480;

    private const string JoinedBefore =
        "FFFFFFFF000000000000FFFFFFFFFFFF3030000000000000FFFFFFFFFFFFFFFF000000000000FFFFFFFF0000333300030003" +
        "030300000000FFFFFFFF000000000000FFFFFFFF0000333300030003030300000003F0FFF0FF000000000000F0FFF0FF0000" +
        "000000000000000000000000FFFFFFFF000000000000FFFFFFFFFFFF3030000000000000FFFFFFFFFFFFFFFF000000000000" +
        "FFFFFFFF0000333300030003030300030000FFFFFFFF000000000000FFFFFFFF0000333300030003030300030000FFFFFFFF" +
        "000000000000F0FFFFFF0000000000000000000000000000FFFFFFFF000000000000FFFFFFFFFFFF3030000000000000FFFF" +
        "FFFFFFFFFFFF000000000000FFFFFFFF0000333300030003030300030000FFFFFFFF000000000000FFFFFFFF000033330003" +
        "0003030300030000FFFFFFFF000000000000F0FFFFFF00000000000000000000000000000000000000000000000000000000" +
        "0000000000000000000000000000C00CC000C0CCC0CCC0CC00000000F0FFF0FFF0FFF0FFF0FF00000000C00CC000C0CCC0CC" +
        "C0CC00000000F0FFF0FFF0FFF0FFF0FF00000000C00CC000C0CCC0CCC0CC00000000F0FFF0FFF0FFF0FFF0FF000000000000" +
        "0000000000000000000000000000000000000000000000000000F00FF000C0CCF0FFF0FF00000000FFFFFFFFF0FFF0FFFFFF" +
        "00000000F00FF000F0FFF0FFF0FF00000000FFFFFFFFF0FFF0FFFFFF00000000F00FF000F0FFF0FFF0FF00000000FFFFFFFF" +
        "F0FFF0FFFFFF00000000";

    private static double RadiusMm => StrokeNodesTests.Straight.Curve.MinRadiusMm;

    private enum Outcome
    {
        Rejected,
        Loose,
        Joined,
    }

    // From X on R at an angle, or from far down to R.
    private static readonly (bool FromX, int Degrees)[] Starts = [(true, 25), (true, 35), (true, 45), (false, 30), (false, 60)];

    // How far from the axis of R it starts to go beside it: touching it or not, always closer than the spacing.
    private static int[] Separations => [Spacing - 800, Spacing - 450, Spacing - 300, Spacing - 50];

    private static readonly (string Name, int Degrees)[] Ends =
        [("stops", 0), ("goes on", 0), ("away", 10), ("away", 30), ("away", 60), ("back", 25), ("back", 45)];

    private static readonly string[] Splits = ["whole", "every", "before", "after"];

    private static readonly int[] Leanings = [0, 5];

    private static readonly bool[] EitherWay = [false, true];

    // Every combination, looked at once for all the tests; each on a game of its own, so several at a time.
    private static readonly Lazy<List<(string Name, Outcome Outcome)>> Swept = new(() => [.. SweptPlans().AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(swept =>
        (swept.Name, OutcomeOf(swept.Plan, swept.HasANode, swept.DrawnEnds)))]);

    // The three rows of the review: straight, an arc until nearly beside R, and on until away from it, as the 079 sends
    // them, one section for each.
    [Theory]
    [InlineData(3_000, 25, 5, false)]
    [InlineData(3_000, 25, 5, true)]
    [InlineData(2_200, 35, 10, false)]
    [InlineData(2_200, 35, 10, true)]
    [InlineData(1_500, 45, 5, false)]
    [InlineData(1_500, 45, 5, true)]
    public void StrokeBesideTheRoadThatThenGoesAway_IsNotLeftLoose(int lineMm, int degrees, int awayDegrees, bool drawnBackwards)
    {
        var path = PathFrom(-degrees).Line(lineMm).Arc(degrees - awayDegrees).Line(15_000);
        var plan = drawnBackwards ? FromItsEnd(SplitAt(path, 1, 2)) : SplitAt(path, 1, 2);

        Assert.NotEqual(Outcome.Loose, OutcomeOf(plan, hasANode: false, DrawnEndsOf(path)));
    }

    // With no end on R: it comes near, goes beside it and leaves.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StrokeThatOnlyPassesBesideTheRoad_IsNotLeftLoose(bool drawnBackwards)
    {
        var path = new StrokeNodesTests.Path(X.X - 10_000, X.Z - 8_000, 60)
            .Line((8_000 - 1_800 - (RadiusMm * (1 - Cos(60)))) / Sin(60)).Arc(-60).Line(BesideMm).Arc(-60).Line(LastLineMm);
        var plan = drawnBackwards ? FromItsEnd(SplitAt(path, 1, 2, 3, 4)) : SplitAt(path, 1, 2, 3, 4);

        Assert.NotEqual(Outcome.Loose, OutcomeOf(plan, hasANode: false, DrawnEndsOf(path)));
    }

    // Guard: a stroke beside R that another one crosses on its way to R is still that road, for the other one is joined
    // to R by itself.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StrokeBesideTheRoadCrossedByABranch_IsStillReused(bool otherFirst)
    {
        var beside = Section(Narrowest, new(X.X - 6_000, X.Z - 1_800), new(X.X + 6_000, X.Z - 1_800));
        var branch = Section(Narrowest, At(X, Direction(-40), LastLineMm), X);
        var game = GameWith(new([RoadB(Narrowest)]));
        var evaluation = game.Preview(new(otherFirst ? [branch, beside] : [beside, branch]));

        AssertBuildable(evaluation);
        AssertIsReused(evaluation.Parts[otherFirst ? 1 : 0], evaluation);
    }

    // CA-H079-11: the nodes of a curve stay where they are drawn, so they no longer go to R. Closer to each other than
    // the spacing, they do not reject what is all that road: the build makes no node of them.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NodesOfAStrokeThatIsAllTheRoad_KeepNoSpacing(bool drawnBackwards)
    {
        var path = Beside((true, 25), Spacing - 800, 0, ("stops", 0))!;
        var plan = drawnBackwards ? FromItsEnd(Split(path, "every")) : Split(path, "every");
        var game = GameWith(new([RoadB(Narrowest)]));

        var evaluation = game.Preview(plan);

        Assert.All(evaluation.Parts, part => AssertIsReused(part, evaluation));
        var nodes = game.Nodes.Length;
        Assert.True(game.Build(plan).Applied);
        Assert.Equal(nodes, game.Nodes.Length);
    }

    // CA-H079-11: a stroke that is joined in one section is joined with the nodes the tool gives it.
    [Trait("Category", "Slow")]
    [Fact]
    public void AnyStrokeJoinedInOneSection_IsJoinedWithTheNodesOfTheTool()
    {
        var plans =
            from start in Starts
            from separation in Separations
            from degrees in Leanings
            from end in Ends
            let path = Beside(start, separation, degrees, end)
            where path is not null
            from hasANode in EitherWay
            from drawnBackwards in EitherWay
            select (path, hasANode, drawnBackwards, Name: $"{start}, {separation} mm, {degrees}°, {end}, node {hasANode}, backwards {drawnBackwards}");
        Outcome Of(RoadPlan plan, bool hasANode, bool drawnBackwards, StrokeNodesTests.Path path) =>
            OutcomeOf(drawnBackwards ? FromItsEnd(plan) : plan, hasANode, DrawnEndsOf(path));

        var joined = plans.AsParallel().AsOrdered().WithDegreeOfParallelism(4)
            .Where(drawn => Of(SplitAt(drawn.path), drawn.hasANode, drawn.drawnBackwards, drawn.path) == Outcome.Joined)
            .Select(drawn => (drawn.Name, Outcome: Of(
                CurveNodeCrossTests.Split(drawn.path.Build(), Narrowest), drawn.hasANode, drawn.drawnBackwards, drawn.path)))
            .ToList();

        var worse = joined.Where(drawn => drawn.Outcome != Outcome.Joined).Select(drawn => $"{drawn.Name}: {drawn.Outcome}").ToList();
        Assert.True(worse.Count == 0, $"{worse.Count} of {joined.Count}: {string.Join(" | ", worse.Take(8))}");
        Assert.True(joined.Count > 100);
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void AnyStrokeBesideABuiltRoad_IsNeverBuiltLoose()
    {
        var loose = Swept.Value.Where(swept => swept.Outcome == Outcome.Loose).Select(swept => swept.Name).ToList();

        Assert.True(loose.Count == 0, $"{loose.Count} of {Swept.Value.Count}: {string.Join(" | ", loose.Take(5))}");
        Assert.True(Swept.Value.Count(swept => swept.Outcome == Outcome.Joined) > 100);
    }

    // What was joined before the story still is, whatever the nodes of the stroke (previa r868, H5).
    [Trait("Category", "Slow")]
    [Fact]
    public void AnyStrokeJoinedBeforeTheStory_IsStillJoined()
    {
        Assert.Equal(SweptBefore, Swept.Value.Count);
        var worse = Swept.Value
            .Where((swept, i) => (Convert.ToInt32(JoinedBefore[i / 4].ToString(), 16) & (8 >> (i % 4))) != 0 && swept.Outcome != Outcome.Joined)
            .Select(swept => $"{swept.Name}: {swept.Outcome}").ToList();

        Assert.True(worse.Count == 0, $"{worse.Count} of {Swept.Value.Count}: {string.Join(" | ", worse.Take(5))}");
    }

    private static IEnumerable<(string Name, RoadPlan Plan, bool HasANode, Mm2[] DrawnEnds)> SweptPlans() =>
        from start in Starts
        from separation in Separations
        from degrees in Leanings
        from end in Ends
        let path = Beside(start, separation, degrees, end)
        where path is not null
        from split in Splits
        let plan = Split(path, split)
        from hasANode in EitherWay
        from drawnBackwards in EitherWay
        select (
            $"{(start.FromX ? "X" : "far")} {start.Degrees}°, {separation} mm, {degrees}°, {end.Name} {end.Degrees}°, {split}, node {hasANode}, backwards {drawnBackwards}",
            drawnBackwards ? FromItsEnd(plan) : plan, hasANode, DrawnEndsOf(path));

    private static RoadPlan Split(StrokeNodesTests.Path path, string split)
    {
        var last = path.Build().Primitives.Length;

        return split switch
        {
            "every" => SplitAt(path, [.. Enumerable.Range(1, last - 1)]),
            "before" => SplitAt(path, 2),
            "after" when last > 3 => SplitAt(path, 3),
            _ => SplitAt(path),
        };
    }

    // It starts, goes beside R from that far of it, leaving it by those few degrees, and ends; null where a piece of it
    // would be too short to be drawn. Its third primitive is the one beside R.
    private static StrokeNodesTests.Path? Beside(
        (bool FromX, int Degrees) start, int separationMm, int degrees, (string Name, int Degrees) end)
    {
        var turned = RadiusMm * (Cos(degrees) - Cos(start.Degrees));
        var line = start.FromX ? (separationMm - turned) / Sin(start.Degrees) : LastLineMm;
        if (line < MinLineMm)
        {
            return null;
        }

        var path = start.FromX
            ? PathFrom(-start.Degrees).Line(line).Arc(start.Degrees - degrees)
            : new StrokeNodesTests.Path(X.X - LastLineMm, X.Z - separationMm - (line * Sin(start.Degrees)) - turned, start.Degrees)
                .Line(line).Arc(-start.Degrees - degrees);
        path = path.Line(BesideMm);
        var back = separationMm + (BesideMm * Sin(degrees)) + (RadiusMm * (Cos(end.Degrees) - Cos(degrees)));

        return end.Name switch
        {
            "stops" => path,
            "goes on" => path.Line(2 * BesideMm),
            "away" => path.Arc(degrees - end.Degrees).Line(LastLineMm),
            _ => back / Sin(end.Degrees) < MinLineMm ? null : path.Arc(degrees + end.Degrees).Line(back / Sin(end.Degrees)),
        };
    }

    private static double Sin(int degrees) => Math.Sin(degrees * Math.PI / 180);

    private static double Cos(int degrees) => Math.Cos(degrees * Math.PI / 180);

    private static Mm2[] DrawnEndsOf(StrokeNodesTests.Path path) =>
        [path.Build().Points[0].Position, path.Build().Points[^1].Position];

    // What the plan does over R, whole or with a node: built, no road of the network may end where nothing was drawn to
    // end, nor a stroke drawn from R or to it end beside R.
    private static Outcome OutcomeOf(RoadPlan plan, bool hasANode, Mm2[] drawnEnds)
    {
        var node = new Mm2(X.X + BuiltNodeAfterXMm, X.Z);
        var (west, east) = (new Mm2(X.X - 25_000, X.Z), new Mm2(X.X + 25_000, X.Z));
        var game = GameWith(new(hasANode ? [Section(Narrowest, west, node), Section(Narrowest, node, east)] : [RoadB(Narrowest)]));
        if (!game.Build(plan).Applied)
        {
            return Outcome.Rejected;
        }

        Mm2[] ends = [west, east, .. drawnEnds.Where(end => Math.Abs(end.Z - X.Z) > 2)];
        var isLoose = game.Nodes.Any(at => game.BranchesAt(at) == 1 && ends.All(end => StrokeNodesTests.DistanceSquared(at, end) > 8));

        return isLoose ? Outcome.Loose : Outcome.Joined;
    }
}
