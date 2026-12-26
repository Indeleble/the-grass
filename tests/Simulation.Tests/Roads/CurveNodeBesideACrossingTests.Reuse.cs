using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// CA-H079b5-6 (previa r868, H1): what leaves a junction and then goes beside the built road is that road, and a run of
// pieces is looked at as one, wherever its nodes are.
public sealed partial class CurveNodeBesideACrossingTests
{
    private static readonly Dictionary<string, RoadPlan> BesideR = new(StringComparer.Ordinal)
    {
        ["one, 35°"] = Whole(PathFrom(-35).Line(2_200).Arc(35).Line(20_000)),
        ["one, 45°"] = Whole(PathFrom(-45).Line(1_500).Arc(45).Line(20_000)),
        ["one, 35° and away at 5°"] = Whole(PathFrom(-35).Line(700).Arc(35).Line(12_000).Arc(-5).Line(8_000)),
        ["two, 25°"] = SplitAt(PathFrom(-25).Line(3_700).Arc(25).Line(18_000), 1),
        ["two, 30°"] = SplitAt(PathFrom(-30).Line(3_100).Arc(30).Line(18_000), 1),
        ["three, 30°"] = SplitAt(PathFrom(-30).Line(3_100).Arc(30).Line(9_000).Line(9_000), 1, 3),
    };

    public static TheoryData<string, bool> StrokesBesideR()
    {
        var data = new TheoryData<string, bool>();
        foreach (var name in BesideR.Keys.Order(StringComparer.Ordinal))
        {
            data.Add(name, false);
            data.Add(name, true);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(StrokesBesideR))]
    public void StrokeThatLeavesAJunctionAndGoesBesideTheRoad_IsReused(string name, bool drawnBackwards)
    {
        var game = GameWith(new([RoadB(Narrowest)]));
        var plan = drawnBackwards ? FromItsEnd(BesideR[name]) : BesideR[name];
        var evaluation = game.Preview(plan);

        Assert.All(evaluation.Parts, part => AssertIsReused(part, evaluation));
        Assert.True(game.Build(plan).Applied);
    }

    // The same line, whole and with a node on it: no chord of it goes beside the road, so no piece of it is that road.
    [Theory(Skip = WaitsFor079)]
    [InlineData(false)]
    [InlineData(true)]
    public void StraightBranchWithANodeOnIt_IsNotReused(bool drawnBackwards)
    {
        var path = PathFrom(-25).Line(2_100).Line(2_100);
        var plan = drawnBackwards ? FromItsEnd(SplitAt(path, 1)) : SplitAt(path, 1);
        var game = GameWith(new([RoadB(Narrowest)]));

        Assert.DoesNotContain(RoadPlanReasons.ReusedRoad, CodesOf(game.Preview(Whole(path))));
        Assert.DoesNotContain(RoadPlanReasons.ReusedRoad, CodesOf(game.Preview(plan)));
    }

    // CA-H079b5-3 with a node on the bow: from one point of the road to another.
    [Fact]
    public void BowOfTwoPiecesWithBothEndsOnABuiltRoad_IsStillReused()
    {
        var top = new Mm2(X.X, X.Z - 1_200);
        var game = GameWith(new([RoadB(Narrowest)]));
        var evaluation = game.Preview(new([
            Section(Narrowest, new(X.X - 2_500, X.Z), top), Section(Narrowest, top, new(X.X + 2_500, X.Z))]));

        Assert.All(evaluation.Parts, part => AssertIsReused(part, evaluation));
    }

    // Beside the road in its last piece, which leaves it further than the spacing and so is not that road: neither is
    // the piece before it, or the road that is built would not reach the junction.
    [Fact]
    public void PieceBeforeOneThatEndsAwayFromTheRoad_IsNotReused()
    {
        var game = GameWith(new([RoadB(Narrowest)]));
        var plan = SplitAt(PathFrom(-30).Line(3_100).Arc(30).Line(3_000).Arc(-60).Line(LastLineMm), 1);

        Assert.DoesNotContain(RoadPlanReasons.ReusedRoad, CodesOf(game.Preview(plan)));
    }

    // A branch near the least angle of a road that curves, on the inside and on the outside of the curve: the angle is
    // that with the road beside each chord.
    [Theory]
    [InlineData(-23)]
    [InlineData(23)]
    public void ShortPieceThatLeavesABuiltCurve_IsNotReused(int degrees)
    {
        const int HalfMm = 20_000;
        const int SagittaMm = 2_000;
        var curve = new Stroke([new(new Mm2(X.X - (2 * HalfMm), X.Z)), new(X)], [new Primitive(SagittaMm)]);
        var game = GameWith(new([new RoadPlanSection(curve, Narrowest)]));
        var back = 180 + (2 * Math.Atan2(SagittaMm, HalfMm) * 180 / Math.PI);
        var path = PathFrom(back + degrees).Line(4_500).Arc(Math.Sign(degrees) * 60).Line(LastLineMm);
        var evaluation = game.Preview(SplitAt(path, 1));

        AssertBuildable(evaluation);
        Assert.DoesNotContain(RoadPlanReasons.ReusedRoad, CodesOf(evaluation));
    }

    private static void AssertIsReused(PlanPart part, PlanEvaluation evaluation)
    {
        Assert.True(part.Class == PlanPartClass.Adjusted, Describe(evaluation));
        Assert.Equal([RoadPlanReasons.ReusedRoad], part.Reasons.Select(reason => reason.Code).Distinct());
    }

    private static RoadPlan Whole(StrokeNodesTests.Path path) => SplitAt(path);

    // The path in one section, or in those that its points of these indices leave.
    private static RoadPlan SplitAt(StrokeNodesTests.Path path, params int[] nodes)
    {
        var stroke = path.Build();
        int[] ends = [0, .. nodes, stroke.Points.Length - 1];

        return new([.. ends.Zip(ends.Skip(1)).Select(pair => new RoadPlanSection(
            new Stroke(stroke.Points[pair.First..(pair.Second + 1)], stroke.Primitives[pair.First..pair.Second]), Narrowest))]);
    }
}
