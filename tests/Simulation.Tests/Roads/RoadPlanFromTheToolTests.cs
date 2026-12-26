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
public sealed partial class RoadPlanFromTheToolTests(ITestOutputHelper output)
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
        var tilt = which switch
        {
            "start of a curve" => -0.7,
            "between two curves" => 0.7,
            _ => 0,
        };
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

    // CA-H079-7c, CU-11: a loop that crosses itself with a curve that starts 2 m past the crossing, as close as the
    // rounded points let it be.
    [Theory]
    [InlineData(90, true)]
    [InlineData(35, true)]
    [InlineData(90, false)]
    public void LoopWithACurveBesideItsCrossing_IsBuildableFromTheSpacing(double degrees, bool isBuildable)
    {
        var plan = LoopAtTheSpacing(degrees, isUnder: !isBuildable);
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

    // CA-H079-10, «Unión de extremos»: the stroke has several sections, so its end joins its own start as another road.
    [Fact]
    public void EndThatTouchesTheStartOfItsOwnStroke_MakesATWithIt()
    {
        var plan = Assembled(new PlanStroke([new(60_000, 60_000), new(90_000, 60_000), new(90_000, 80_000), new(75_000, 80_000), new(75_000, 60_500)]));
        var game = new CurveNodeGame();

        AssertBuildable(game.Preview(plan));
        Assert.True(game.Build(plan).Applied);
        Assert.Equal(3, game.BranchesAt(new(75_000, 60_000)));
    }

    // CA-H079-4: the split changes no axis, and what could be built still can. A stroke that could not may change its
    // reasons, as its plan has more nodes: each change is in the table, with how many strokes make it.
    [Fact]
    public void RandomPlans_KeepTheirAxis_AndChangeTheirReasonsOnlyAsInTheTable()
    {
        var kept = (Buildable: 0, Rejected: 0);
        var changes = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var plan in RandomPlans())
        {
            for (var stroke = 0; stroke < plan.Strokes.Length; stroke++)
            {
                var sections = plan.SectionsOf(stroke);
                AssertSameAxis(plan.Whole.Sections[stroke], [.. sections.Select(i => plan.Split.Sections[i])]);
                var (old, now) = (RejectionsOf([plan.Before.Parts[stroke]]), RejectionsOf(sections.Select(i => plan.After.Parts[i])));
                if (old.SetEquals(now))
                {
                    kept = old.Count == 0 ? (kept.Buildable + 1, kept.Rejected) : (kept.Buildable, kept.Rejected + 1);
                    continue;
                }

                var change = $"{TextOf(old)} → {TextOf(now)}";
                changes[change] = changes.GetValueOrDefault(change) + 1;
                output.WriteLine($"Trial {plan.Trial}, stroke {stroke}: {change}");
            }
        }

        output.WriteLine($"{kept}{Environment.NewLine}{string.Join(Environment.NewLine, changes.Select(change => $"[\"{change.Key}\"] = {change.Value},"))}");
        Assert.Equal(AdmittedChanges, changes);
        Assert.Equal((165, 53), kept);
    }

    // CA-H079-4: no overlap is lost with the split. Where two surfaces of the plan touch away from a common node, worked
    // out without the evaluator, one of the two strokes is still rejected for it: that they overlap or, as they share a
    // node elsewhere, that they make a ring of too few nodes or meet at too sharp an angle.
    [Fact]
    public void RandomPlans_WithSurfacesThatTouchAwayFromANode_AreStillRejectedForIt()
    {
        var contacts = 0;
        foreach (var plan in RandomPlans())
        {
            foreach (var contact in RoadPlanContacts.AwayFromANode(plan.Split, plan.SectionStrokes, plan.Game.Network, Rules))
            {
                contacts++;
                var sections = plan.SectionsOf(contact.Stroke).Concat(contact.Other is { } other ? plan.SectionsOf(other) : []);
                var reasons = RejectionsOf(sections.Select(i => plan.After.Parts[i]));
                Assert.True(reasons.Overlaps(ReasonsOfAContact), $"Trial {plan.Trial}, {contact}: [{string.Join(", ", reasons)}]");
            }
        }

        output.WriteLine($"{contacts} contacts");
        Assert.True(contacts > 0);
    }

    private static readonly string[] ReasonsOfAContact =
        [RoadPlanReasons.Overlap, RoadPlanReasons.SelfOverlap, RoadPlanReasons.MinRing, JunctionLimits.AngleReason];

    // The overlap of a junction, whose platform does not fit, names two roads; that of two surfaces, one.
    private const string JunctionOverlap = "overlap in a junction";

    private static string TextOf(SortedSet<string> reasons) => reasons.Count == 0 ? "buildable" : string.Join(", ", reasons);

    // Half of them over a built road.
    private static IEnumerable<RandomPlan> RandomPlans()
    {
        var random = new Random(Seed);
        for (var trial = 0; trial < Trials; trial++)
        {
            PlanStroke[] strokes = [.. Enumerable.Range(0, random.Next(1, 3))
                .Select(_ => trial % 4 < 2 ? RandomStroke(random) : RandomWay(random))];
            var game = trial % 2 == 0 ? new CurveNodeGame() : GameWith(RandomRoad(random));
            var (whole, split) = (Whole(strokes), Assembler().Assemble(strokes));

            yield return new(
                trial, strokes, game, whole, game.Preview(whole), split.Plan, game.Preview(split.Plan), [.. split.SectionStrokes]);
        }
    }

    /// <param name="Whole">The plan as it was sent before the story, a section each stroke, and what it was given.</param>
    /// <param name="SectionStrokes">The stroke of each section of the plan as it is sent now.</param>
    private sealed record RandomPlan(
        int Trial, PlanStroke[] Strokes, CurveNodeGame Game, RoadPlan Whole, PlanEvaluation Before, RoadPlan Split, PlanEvaluation After,
        int[] SectionStrokes)
    {
        public List<int> SectionsOf(int stroke) =>
            [.. Enumerable.Range(0, SectionStrokes.Length).Where(section => SectionStrokes[section] == stroke)];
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

    private static RoadPlan LoopAtTheSpacing(double degrees, bool isUnder)
    {
        var spacing = (long)Spacing * Spacing;
        var plans = Enumerable.Range(-6, 13).Select(more => Assembled(Loop(degrees, Spacing + more)))
            .Select(plan => (Plan: plan, Squared: RoadPlanTopology.SquaredDistance(plan.Sections[^2].Stroke.Points[0].Position, Crossing)))
            .ToList();

        return isUnder
            ? plans.Where(plan => plan.Squared < spacing).MaxBy(plan => plan.Squared).Plan
            : plans.Where(plan => plan.Squared >= spacing).MinBy(plan => plan.Squared).Plan;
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

    // One that goes on without going back on itself: turns of up to 80° and sides with room for them.
    private static PlanStroke RandomWay(Random random)
    {
        var (at, heading) = (new Mm2(random.Next(90_000, 130_000), random.Next(90_000, 130_000)), random.Next(360));
        var points = new List<Mm2> { at };
        for (var side = random.Next(2, 5); side > 0; side--)
        {
            at = At(at, heading, random.Next(5_000, 20_000));
            points.Add(at);
            heading += random.Next(-80, 81);
        }

        return new(points);
    }

    private static RoadPlan RandomRoad(Random random)
    {
        var from = RandomPoint(random);

        return new([RoadPlanPiecesTests.Road(WidthMm, from, At(from, random.Next(360), random.Next(10_000, 40_000)))]);
    }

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

    private static CurveNodeGame GameWith(Mm2 from, Mm2 to) => GameWith(new([RoadPlanPiecesTests.Road(WidthMm, from, to)]));

    private static CurveNodeGame GameWith(RoadPlan built)
    {
        var game = new CurveNodeGame();
        Assert.True(game.Build(built).Applied);
        game.FinishAll();

        return game;
    }

    // The arcs themselves, not their chords: half an arc may take fewer chords than its half of the whole one, and a chord
    // strays up to a centimetre from its arc (ArcSampling).
    private static void AssertSameAxis(RoadPlanSection whole, List<RoadPlanSection> split)
    {
        var toleranceMm = Limits.Curve.ToleranceMm + 1;
        var before = Fine(whole.Stroke);
        (double X, double Z)[] after = [before[0], .. split.SelectMany(section => Fine(section.Stroke).Skip(1))];

        Assert.Equal((before[0], before[^1]), (after[0], after[^1]));
        Assert.All(split.Zip(split.Skip(1)), pair => Assert.Equal(pair.First.Stroke.Points[^1], pair.Second.Stroke.Points[0]));
        AssertBeside(before, after, toleranceMm);
        AssertBeside(after, before, toleranceMm);
    }

    private static void AssertBeside((double X, double Z)[] axis, (double X, double Z)[] other, int toleranceMm)
    {
        var (distance, furthest) = axis.Max(point => (other.Zip(other.Skip(1)).Min(chord => DistanceTo(point, chord)), point));

        Assert.True(distance <= toleranceMm, $"{distance:0.00} mm off at {furthest}");
    }

    private static double DistanceTo((double X, double Z) point, ((double X, double Z) From, (double X, double Z) To) chord)
    {
        var (x, z) = (chord.To.X - chord.From.X, chord.To.Z - chord.From.Z);
        var along = Math.Clamp((((point.X - chord.From.X) * x) + ((point.Z - chord.From.Z) * z)) / ((x * x) + (z * z)), 0, 1);

        return Math.Sqrt(Math.Pow(point.X - chord.From.X - (along * x), 2) + Math.Pow(point.Z - chord.From.Z - (along * z), 2));
    }

    // The axis of a stroke with 32 chords an arc, a tenth of a millimetre from it, and its ends as they are.
    private static (double X, double Z)[] Fine(Stroke stroke)
    {
        const int Chords = 32;
        var points = new List<(double X, double Z)> { (stroke.Points[0].Position.X, stroke.Points[0].Position.Z) };
        for (var i = 0; i < stroke.Primitives.Length; i++)
        {
            var (from, to) = (stroke.Points[i].Position, stroke.Points[i + 1].Position);
            if (stroke.Primitives[i].SagittaMm is not 0 and var sagitta)
            {
                points.AddRange(Enumerable.Range(1, Chords - 1).Select(k => OnTheArc(from, to, sagitta, (double)k / Chords)));
            }

            points.Add((to.X, to.Z));
        }

        return [.. points];
    }

    // The sagitta is positive to the left of the way, which then turns right: from east to south, a positive angle.
    private static (double X, double Z) OnTheArc(Mm2 from, Mm2 to, int sagittaMm, double part)
    {
        var (x, z) = ((double)to.X - from.X, (double)to.Z - from.Z);
        var chord = Math.Sqrt((x * x) + (z * z));
        var radius = ((chord * chord / 4) + ((double)sagittaMm * sagittaMm)) / (2 * sagittaMm);
        var (centreX, centreZ) = (
            from.X + (x / 2) + (z / chord * (sagittaMm - radius)), from.Z + (z / 2) - (x / chord * (sagittaMm - radius)));
        var (sin, cos) = Math.SinCos(4 * Math.Atan(2 * sagittaMm / chord) * part);
        var (fromX, fromZ) = (from.X - centreX, from.Z - centreZ);

        return (centreX + (fromX * cos) - (fromZ * sin), centreZ + (fromX * sin) + (fromZ * cos));
    }

    private static SortedSet<string> RejectionsOf(IEnumerable<PlanPart> parts) => new(
        parts.Where(part => part.Class == PlanPartClass.NotBuildable).SelectMany(part => part.Reasons)
            .Select(reason => reason.Code == RoadPlanReasons.Overlap && reason.Parameters.Length > 1 ? JunctionOverlap : reason.Code)
            .Where(code => code is not (RoadPlanReasons.JoinedNode or RoadPlanReasons.ReusedRoad)),
        StringComparer.Ordinal);

    private static void AssertBuildable(PlanEvaluation evaluation) =>
        Assert.True(evaluation.Parts.All(part => part.Class != PlanPartClass.NotBuildable), string.Join(", ", CodesOf(evaluation)));

    private static SortedSet<string> CodesOf(PlanEvaluation evaluation) =>
        new(evaluation.Parts.SelectMany(part => part.Reasons).Select(reason => reason.Code), StringComparer.Ordinal);
}
