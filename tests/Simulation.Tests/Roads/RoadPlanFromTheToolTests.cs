using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 079: the plans the tool assembles, one section between each two nodes, evaluated and
// built with the rules of data/. A turn is towards the south when positive; north is −Z.
public sealed class RoadPlanFromTheToolTests(ITestOutputHelper output)
{
    private const int Seed = 79;
    private const int Trials = 200;

    private static readonly RoadPlanRules Rules = RoadRulesOfData.Rules;

    private static int Spacing => Rules.MinNodeSpacingMm;

    private static int WidthMm => Rules.Types[0].MinWidthMm;

    // CA-H079-5 and CA-H078-1: what is confirmed has a node where each curve starts and ends, or one in its middle.
    [Theory]
    [InlineData(90, 4, 3)]
    [InlineData(30, 3, 2)]
    public void AKink_IsBuiltWithTheNodesOfItsCurve(double degrees, int nodes, int sections)
    {
        var plan = Assembled(Turning(degrees));
        var game = new CurveNodeGame();

        AssertBuildable(game.Preview(plan));
        Assert.True(game.Build(plan).Applied);
        Assert.Equal((nodes, sections), (game.Nodes.Length, game.Live.Count()));
    }

    // CA-H079-7: the node where a curve starts, the one in the middle of a short curve and the one between two curves,
    // 1 mm under the spacing from a built node and at the spacing.
    [Theory]
    [InlineData("start of a curve")]
    [InlineData("middle of a curve")]
    [InlineData("between two curves")]
    public void NodeOfACurveBesideABuiltNode_IsNodeSpacingUnderTheSpacing(string which)
    {
        // Each with its node after the first section, and the heading of the axis there.
        var (plan, heading) = which switch
        {
            "start of a curve" => (Assembled(Turning(90)), 0.0),
            "middle of a curve" => (Assembled(Turning(30)), 15.0),
            _ => (Assembled(TwoTurnsOf45()), 45.0),
        };
        Assert.True(plan.Sections.Length > 1);
        var node = plan.Sections[which == "between two curves" ? 1 : 0].Stroke.Points[^1].Position;

        // On the outside of the curve and tilted towards its arc, so that the node is the closest point of the trace.
        var tilt = which == "between two curves" ? 0.7 : 0;
        var outside = heading - 90 - tilt;
        foreach (var isUnder in new[] { true, false })
        {
            var built = AtTheSpacing(node, outside, isUnder);
            var game = GameWith(built, At(built, outside, 15_000));
            var before = game.StateHash();
            var evaluation = game.Preview(plan);
            if (isUnder)
            {
                Assert.Equal([RoadPlanReasons.NodeSpacing], CodesOf(evaluation));
                Assert.False(game.Build(plan).Applied);
                Assert.Equal(before, game.StateHash());
            }
            else
            {
                AssertBuildable(evaluation);
            }
        }
    }

    // CA-H079-7c, CU-11: a loop that crosses itself with a curve that starts 2 m past the crossing. At 35° the points
    // are rounded, and three millimetres more keep the node from falling under the spacing.
    [Theory]
    [InlineData(90, 0, true)]
    [InlineData(35, 3, true)]
    [InlineData(90, -1, false)]
    public void LoopWithACurveBesideItsCrossing_IsBuildableFromTheSpacing(double degrees, int overTheSpacingMm, bool isBuildable)
    {
        var plan = Assembled(Loop(degrees, Spacing + overTheSpacingMm));
        var game = new CurveNodeGame();
        var evaluation = game.Preview(plan);

        if (!isBuildable)
        {
            Assert.Equal([RoadPlanReasons.NodeSpacing], CodesOf(evaluation));
            return;
        }

        AssertBuildable(evaluation);
        Assert.True(game.Build(plan).Applied);

        // The last curve starts at the node: it is the last section but one.
        Assert.Contains(plan.Sections[^2].Stroke.Points[0].Position, game.Nodes);
        Assert.Equal(4, game.BranchesAt(Crossing));
    }

    // CA-H079-10: a ring drawn in one stroke has a node at each end of its curves.
    [Fact]
    public void RingDrawnInOneStroke_IsBuildable()
    {
        var plan = Assembled(Stroke((60, 60), (90, 60), (90, 90), (60, 90), (60, 60)));

        AssertBuildable(new CurveNodeGame().Preview(plan));
        Assert.All(plan.Sections, section => Assert.NotEqual(section.Stroke.Points[0].Position, section.Stroke.Points[^1].Position));
    }

    // CA-H079-10 (guard): with fewer than three nodes it is no ring: there and back, and two arcs.
    [Theory]
    [InlineData(0)]
    [InlineData(4_000)]
    public void RingOfFewerThanThreeNodes_IsStillMinRing(int sagittaMm)
    {
        var span = new PlanSpan(new Primitive(sagittaMm));
        var stroke = new PlanStroke([new(60_000, 60_000), new(80_000, 60_000), new(60_000, 60_000)], new Anchor[3], [span, span]);

        Assert.Contains(RoadPlanReasons.MinRing, CodesOf(new CurveNodeGame().Preview(Assembled(stroke))));
    }

    // CA-H079-4: the split changes no axis, and a section of the plan before it is buildable, or not and for what, as
    // those that cover it now. Two kinds of plans the user decided on are counted apart: a node of a curve closer than
    // the spacing to another node, and a true overlap that sharing the crossing hid.
    [Fact]
    public void RandomPlans_KeepTheirAxisAndTheirClass()
    {
        var random = new Random(Seed);
        var kinds = new SortedDictionary<Outcome, int>();
        for (var trial = 0; trial < Trials; trial++)
        {
            PlanStroke[] strokes = [.. Enumerable.Range(0, random.Next(1, 3)).Select(_ => RandomStroke(random))];
            var game = trial % 2 == 0 ? new CurveNodeGame() : GameWith(RandomPoint(random), RandomPoint(random));
            var (whole, split) = (Whole(strokes), Assembler().Assemble(strokes));
            var (before, after) = (game.Preview(whole), game.Preview(split.Plan));
            for (var stroke = 0; stroke < strokes.Length; stroke++)
            {
                var sections = Enumerable.Range(0, split.Plan.Sections.Length).Where(i => split.SectionStrokes[i] == stroke).ToList();
                AssertSameAxis(whole.Sections[stroke], [.. sections.Select(i => split.Plan.Sections[i])]);
                var old = RejectionsOf([before.Parts[stroke]]);
                var now = RejectionsOf(sections.Select(i => after.Parts[i]));
                var kind = OutcomeOf(old, now);
                kinds[kind] = kinds.GetValueOrDefault(kind) + 1;
                if (kind is Outcome.NowOverlaps or Outcome.Other)
                {
                    output.WriteLine($"{kind}, trial {trial}, stroke {stroke}: [{string.Join(", ", old)}] → [{string.Join(", ", now)}]: "
                        + string.Join(" | ", strokes.Select(drawn => string.Join(" → ", drawn.Points))));
                }
            }
        }

        output.WriteLine(string.Join(", ", kinds));
        Assert.DoesNotContain(Outcome.Other, kinds.Keys);
        Assert.True(kinds[Outcome.StillBuildable] > 0 && kinds[Outcome.StillRejected] > 0);
    }

    private enum Outcome
    {
        StillBuildable,
        StillRejected,
        NowNodeSpacing,
        NowOverlaps,
        Other,
    }

    private static Outcome OutcomeOf(SortedSet<string> old, SortedSet<string> now)
    {
        if (old.SetEquals(now))
        {
            return old.Count == 0 ? Outcome.StillBuildable : Outcome.StillRejected;
        }

        string[] added = [.. now.Except(old)];
        var isOneOfTheTwo = old.IsSubsetOf(now)
            && added.All(code => code is RoadPlanReasons.NodeSpacing or RoadPlanReasons.Overlap);

        return !isOneOfTheTwo ? Outcome.Other
            : added.Contains(RoadPlanReasons.Overlap) ? Outcome.NowOverlaps
            : Outcome.NowNodeSpacing;
    }

    // CA-H079-4: the strokes with arcs of PlanArcsAndAnchorsTests, as placed.
    [Fact]
    public void StrokesWithArcs_KeepTheirAxis()
    {
        var (line, arc) = (default(PlanSpan), new PlanSpan(new Primitive(2_000), IsAdjusted: true));
        PlanStroke[] strokes =
        [
            new([new(0, 0), new(10_000, 0), new(20_000, 0)], new Anchor[3], [arc, line]),
            new([new(0, 0), new(10_000, 0), new(20_000, 0), new(30_000, 0)], new Anchor[4], [line, arc, line]),
            new([new(110_000, 90_000), new(100_000, 100_000), new(90_000, 90_000)], new Anchor[3], [arc, arc]),
        ];

        foreach (var stroke in strokes)
        {
            var whole = new Stroke(
                [.. stroke.Points.Select(point => new StrokePoint(point))], [.. stroke.Spans.Select(span => span.Primitive)]);
            AssertSameAxis(new(whole, WidthMm), [.. Assembled(stroke).Sections]);
        }
    }

    private static readonly Mm2 Crossing = new(80_000, 100_000);

    // East through the crossing and round by the south, back across it towards the north-west at that angle, with a
    // last curve of 60° (90° at a right angle) that starts that far past the crossing.
    private static PlanStroke Loop(double degrees, int nodeMm)
    {
        var heading = 180 + degrees;
        var turn = degrees == 90 ? -90 : 60;
        var reach = Rules.Types[0].MinCurveRadiusMm * Math.Tan(Math.Abs(turn) * Math.PI / 360);
        var (enters, corner) = (At(Crossing, heading, -25_000), At(Crossing, heading, nodeMm + reach));
        Mm2[] points =
        [
            new(60_000, Crossing.Z), new(125_000, Crossing.Z), new(125_000, enters.Z), enters, corner, At(corner, heading + turn, 15_000),
        ];

        return new(points);
    }

    private static PlanStroke Turning(double degrees)
    {
        var corner = new Mm2(100_000, 100_000);

        return new([new(80_000, 100_000), corner, At(corner, degrees, 20_000)]);
    }

    // Two curves with about a metre of line between them.
    private static PlanStroke TwoTurnsOf45()
    {
        var first = new Mm2(100_000, 100_000);
        var second = At(first, 45, 3_500);

        return new([new(80_000, 100_000), first, second, At(second, 90, 20_000)]);
    }

    private static PlanStroke Stroke(params (int X, int Z)[] metres) =>
        new(metres.Select(point => new Mm2(point.X * 1_000, point.Z * 1_000)));

    private static PlanStroke RandomStroke(Random random) =>
        new(Enumerable.Range(0, random.Next(3, 6)).Select(_ => RandomPoint(random)));

    private static Mm2 RandomPoint(Random random) => new(random.Next(80_000, 140_000), random.Next(80_000, 140_000));

    private static Mm2 At(Mm2 from, double headingDegrees, double alongMm)
    {
        var radians = headingDegrees * Math.PI / 180;

        return new(
            from.X + (int)Math.Round(alongMm * Math.Cos(radians)), from.Z + (int)Math.Round(alongMm * Math.Sin(radians)));
    }

    // The point that way closest to the spacing from the node, on one side of it.
    private static Mm2 AtTheSpacing(Mm2 node, double headingDegrees, bool isUnder)
    {
        var ideal = At(node, headingDegrees, Spacing);
        var around = Enumerable.Range(-3, 7).SelectMany(x => Enumerable.Range(-3, 7).Select(z => new Mm2(ideal.X + x, ideal.Z + z)));
        long Squared(Mm2 point) => RoadPlanTopology.SquaredDistance(point, node);
        var spacing = (long)Spacing * Spacing;

        return isUnder
            ? around.Where(point => Squared(point) < spacing).MaxBy(Squared)
            : around.Where(point => Squared(point) >= spacing).MinBy(Squared);
    }

    // The strokes as the assembler sent them before the story: each in one section.
    private static RoadPlan Whole(IEnumerable<PlanStroke> strokes) => new([.. strokes.Select(stroke => new RoadPlanSection(
        StraightStroke.Round([.. stroke.Points], WidthMm, Limits)!.Stroke, WidthMm))]);

    private static StraightStrokeLimits Limits => ((IRoadRulesReader)Rules).StrokeLimitsOf(0);

    private static RoadPlanAssembler Assembler() => new(WidthMm, typeId: 0, Limits);

    private static RoadPlan Assembled(params PlanStroke[] strokes) => Assembler().Assemble(strokes).Plan;

    private static CurveNodeGame GameWith(Mm2 from, Mm2 to)
    {
        var game = new CurveNodeGame();
        Assert.True(game.Build(new([RoadPlanPiecesTests.Road(WidthMm, from, to)])).Applied);
        game.FinishAll();

        return game;
    }

    private static void AssertSameAxis(RoadPlanSection whole, List<RoadPlanSection> split)
    {
        var toleranceMm = Limits.Curve.ToleranceMm + 1;
        var before = RoadPlanTopology.SampleAxis(whole.Stroke);
        Mm2[] after = [before[0], .. split.SelectMany(section => RoadPlanTopology.SampleAxis(section.Stroke).Skip(1))];

        Assert.Equal((before[0], before[^1]), (split[0].Stroke.Points[0].Position, after[^1]));
        Assert.All(split.Zip(split.Skip(1)), pair => Assert.Equal(pair.First.Stroke.Points[^1], pair.Second.Stroke.Points[0]));
        AssertBeside(before, after, toleranceMm);
        AssertBeside(after, before, toleranceMm);
    }

    private static void AssertBeside(Mm2[] axis, Mm2[] other, int toleranceMm) => Assert.All(
        axis, vertex => Assert.True(RoadPlanTopology.ClosestOn(other, vertex).SquaredDistanceMm2 <= (long)toleranceMm * toleranceMm));

    private static SortedSet<string> RejectionsOf(IEnumerable<PlanPart> parts) => new(
        parts.Where(part => part.Class == PlanPartClass.NotBuildable).SelectMany(part => part.Reasons).Select(reason => reason.Code)
            .Where(code => code is not (RoadPlanReasons.JoinedNode or RoadPlanReasons.ReusedRoad)),
        StringComparer.Ordinal);

    private static void AssertBuildable(PlanEvaluation evaluation) =>
        Assert.True(evaluation.Parts.All(part => part.Class != PlanPartClass.NotBuildable), string.Join(", ", CodesOf(evaluation)));

    private static SortedSet<string> CodesOf(PlanEvaluation evaluation) =>
        new(evaluation.Parts.SelectMany(part => part.Reasons).Select(reason => reason.Code), StringComparer.Ordinal);
}
