using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 084 (TD-529): a line and an arc that are not tangent where they meet turn there with
// no room for it, so they are a curve under the minimum radius (roads rule 2), in one section or between two.
public sealed class RoadPlanArcJointTests
{
    private const int Width = 2_000;
    private const int MinRadiusMm = 3_000;

    // What an arc of a quarter of a turn, of the minimum radius or just over, takes of each leg.
    private static readonly int Reach = StraightStrokeTests.ReachOfARightTurn();

    // CA-H084-1: a click of 1° right where the arc of the next kink starts. A millimetre nearer the kink, the arc has no
    // room and the kink is rejected; far from the arc, the gentle turn has room and is built as drawn.
    [Theory]
    [InlineData(1, -1, PlanPartClass.NotBuildable)]
    [InlineData(1, 0, PlanPartClass.NotBuildable)]
    [InlineData(-1, 0, PlanPartClass.NotBuildable)]
    [InlineData(1, 500, PlanPartClass.Buildable)]
    [InlineData(2, 30, PlanPartClass.NotBuildable)]
    [InlineData(2, 0, PlanPartClass.NotBuildable)]
    [InlineData(0, 0, PlanPartClass.Buildable)]
    public void GentleClickWhereTheArcOfAKinkStarts_IsRejected(int turnDegrees, int furtherMm, PlanPartClass expected)
    {
        var part = Assert.Single(PartsOf(ClickBeforeAKink(turnDegrees, furtherMm)));

        AssertPart(expected, part);
    }

    // CA-H084-2: written by hand, as the order of a mod: a line that does not leave or reach the arc along its tangent.
    // The arc is a quarter of a turn of 6 m from (100; 100) to (106; 106), heading east at its start and south at its end.
    [Theory]
    [InlineData(80_000, 100_000, false, PlanPartClass.Buildable)]
    [InlineData(80_000, 99_800, false, PlanPartClass.NotBuildable)]
    [InlineData(80_000, 100_200, false, PlanPartClass.NotBuildable)]
    [InlineData(90_000, 90_000, false, PlanPartClass.NotBuildable)]
    [InlineData(106_000, 126_000, true, PlanPartClass.Buildable)]
    [InlineData(105_800, 126_000, true, PlanPartClass.NotBuildable)]
    [InlineData(106_200, 126_000, true, PlanPartClass.NotBuildable)]
    public void LineThatIsNotTangentToItsArc_IsRejectedInBothOrders(int x, int z, bool afterTheArc, PlanPartClass expected)
    {
        var far = new StrokePoint(new(x, z));
        StrokePoint[] arc = [new(new(100_000, 100_000)), new(new(106_000, 106_000))];
        var stroke = afterTheArc
            ? new Stroke([.. arc, far], [new(QuarterSagittaMm), default])
            : new Stroke([far, .. arc], [default, new(QuarterSagittaMm)]);

        AssertPart(expected, Assert.Single(PartsOf(stroke)));
        AssertPart(expected, Assert.Single(PartsOf(Reversed(stroke))));
    }

    // CA-H084-2b: split as the tool sends it (story 079), the line and the arc are two sections. Both say why; the line
    // after the arc is tangent to it and says nothing.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SplitWhereTheArcStarts_TheTwoSectionsThatMeetThereAreRejected(bool reversed)
    {
        var stroke = ClickBeforeAKink(1, 0);
        var sections = StrokeNodes.Split(reversed ? Reversed(stroke) : stroke, NodeLimits);
        Assert.Equal(3, sections.Count);

        var parts = PartsOf([.. sections]);

        PlanPartClass[] expected = [PlanPartClass.NotBuildable, PlanPartClass.NotBuildable, PlanPartClass.Buildable];
        var classes = parts.Select(part => part.Class);
        Assert.Equal(reversed ? expected.Reverse() : expected, classes);
        Assert.All(parts, part => Assert.All(part.Reasons, reason => Assert.Equal(RoadPlanReasons.MinRadius, reason.Code)));
    }

    // The two sections may each be drawn either way, and in any order in the plan.
    [Fact]
    public void SplitWhereTheArcStarts_IsRejectedHoweverEachSectionIsDrawn()
    {
        var sections = StrokeNodes.Split(ClickBeforeAKink(1, 0), NodeLimits);
        for (var ways = 0; ways < 4; ways++)
        {
            var line = (ways & 1) == 0 ? sections[0] : Reversed(sections[0]);
            var arc = (ways & 2) == 0 ? sections[1] : Reversed(sections[1]);

            Assert.All(PartsOf(line, arc), part => AssertPart(PlanPartClass.NotBuildable, part));
            Assert.All(PartsOf(arc, line), part => AssertPart(PlanPartClass.NotBuildable, part));
        }
    }

    // Between two sections, a turn that is not gentle is a corner of the rule of the junctions, as before.
    [Fact]
    public void CornerBetweenALineAndAnArcOfTwoSections_IsLeftToTheJunctions()
    {
        var line = Line(new(80_000, 90_000), new(100_000, 100_000));
        var arc = new Stroke([new(new(100_000, 100_000)), new(new(106_000, 106_000))], [new(QuarterSagittaMm)]);

        Assert.All(PartsOf(line, arc), part => AssertPart(PlanPartClass.Buildable, part));
    }

    // CA-H084-3: what the rounding of a kink and the tangent curve draw, on the grid, is tangent enough, whole and split.
    [Fact]
    public void WhatTheToolsDraw_IsTangentWholeAndSplit()
    {
        var random = new Random(84);
        for (var trial = 0; trial < 3_000; trial++)
        {
            var heading = random.NextDouble() * 2 * Math.PI;
            var turn = (random.Next(2) == 0 ? 1 : -1) * (3 + (random.NextDouble() * 140)) * Math.PI / 180;
            var kink = new Mm2(100_000, 100_000);
            var (before, after) = (Towards(kink, heading, -random.Next(12_000, 40_000)), Towards(kink, heading + turn, random.Next(12_000, 40_000)));
            AssertTangent(StraightStroke.Round([before, kink, after], Width, Limits)!.Stroke);

            var end = Towards(kink, heading + (turn / 2), random.Next(300, 30_000));
            AssertTangent(Curve(before, kink, end));
        }
    }

    // CA-H084-3, freehand: its joints are the ones the grid turns the most (1.94 mm of sagitta in 60 000 strokes).
    [Fact]
    public void FreehandStrokes_AreTangentWholeAndSplit()
    {
        var random = new Random(840);
        for (var trial = 0; trial < 1_000; trial++)
        {
            var (bend, noise) = (random.Next(3, 60) / 2.0, random.Next(0, 500));
            Mm2[] samples =
            [
                .. Enumerable.Range(0, 80).Select(i => new Mm2(
                    60_000 + (i * 500), 100_000 + (int)(8_000 * Math.Sin(i / bend)) + random.Next(-noise, noise + 1))),
            ];
            AssertTangent(StrokeFitting.Fit(samples, new(Limits.Curve, StrokeToleranceMm: 500))?.Stroke);
        }
    }

    // Rule 2 of the tool, Edit: moving a node of a curve does not make the curve again, and only an arc under the minimum
    // radius rejects the move.
    [Fact]
    public void MovingTheNodeWhereACurveStarts_IsNotRejectedForTheTangent()
    {
        var game = new EditRoadGame();
        var at = new Mm2(100_000, 100_000);
        var (start, joint, end) = (game.Node(new(80_000, 100_000)), game.Node(at), game.Node(new(120_000, 120_000)));
        game.Built(start, joint);
        var arc = game.Network.AddSection(EditRoadGame.Draft(game, game.Network.AddRoad(), joint, end) with
        {
            Stroke = new Stroke([new(at), new(new(120_000, 120_000))], [new Primitive(Sagitta(20_000))]),
        });
        game.Network.Transition(arc, RoadSectionState.UnderConstruction);
        game.Network.Transition(arc, RoadSectionState.Built);

        Assert.Equal(ReasonCode.None, game.Move(joint, new(at.X, at.Z - 300)).Reason);
    }

    private static void AssertTangent(Stroke? stroke)
    {
        if (stroke is null)
        {
            return;
        }

        foreach (var sections in new[] { [stroke], StrokeNodes.Split(stroke, NodeLimits).ToArray() })
        {
            var plan = new RoadPlan([.. sections.Select(section => new RoadPlanSection(section, Width))]);
            var rejected = sections.Where((section, i) => RoadPlanLimits.ReasonsOf(plan, plan, i, RoadRulesOfData.Rules)
                .Any(reason => !IsBetweenTwoLines(section, reason.Reason.Parameters[0])));
            Assert.True(
                !rejected.Any(),
                $"{sections.Length} sections: {string.Join(" → ", stroke.Points.ToArray().Select(point => point.Position))}, {string.Join(", ", stroke.Primitives.ToArray())}");
        }
    }

    // A freehand stroke may have two lines at a turn too short for its arc: a kink of story 039, and no joint of an arc.
    private static bool IsBetweenTwoLines(Stroke section, int primitive) => primitive + 1 < section.Primitives.Length
        && section.Primitives[primitive].SagittaMm == 0 && section.Primitives[primitive + 1].SagittaMm == 0;

    private static Stroke? Curve(Mm2 before, Mm2 at, Mm2 end)
    {
        var fit = CurveModes.FromTangent(at, Tangent.Along(before, at), end, Limits.Curve);
        if (!fit.HasSolution)
        {
            return null;
        }

        var parts = Enumerable.Range(0, fit.Count).Select(i => fit[i]).ToArray();

        return new([new(before), new(at), .. parts.Select(part => new StrokePoint(part.End))], [default, .. parts.Select(part => part.Primitive)]);
    }

    // East, then 90° to the right at (100; 100), with a click before it that turns that many degrees and lies that much
    // further from the kink than where its arc starts.
    private static Stroke ClickBeforeAKink(int turnDegrees, int furtherMm)
    {
        var click = new Mm2(100_000 - Reach - furtherMm, 100_000);
        Mm2[] points = [Towards(click, turnDegrees * Math.PI / 180, -20_000), click, new(100_000, 100_000), new(100_000, 120_000)];

        return StraightStroke.Round(points, Width, Limits)!.Stroke;
    }

    private static Mm2 Towards(Mm2 from, double heading, int distanceMm) => new(
        from.X + (int)Math.Round(distanceMm * Math.Cos(heading)), from.Z + (int)Math.Round(distanceMm * Math.Sin(heading)));

    private static Stroke Line(Mm2 from, Mm2 to) => new([new(from), new(to)], [default(Primitive)]);

    private static Stroke Reversed(Stroke stroke) => new(
        [.. stroke.Points.ToArray().Reverse()],
        [.. stroke.Primitives.ToArray().Reverse().Select(primitive => new Primitive(-primitive.SagittaMm))]);

    // Of a quarter of a turn to the right (towards +Z going east), which bulges to the left: r (1 - cos 45°).
    private static int Sagitta(int radiusMm) => (int)Math.Round(radiusMm * (1 - Math.Sqrt(0.5)));

    private static int QuarterSagittaMm => Sagitta(6_000);

    private static StraightStrokeLimits Limits => ((IRoadRulesReader)RoadRulesOfData.Rules).StrokeLimitsOf(0);

    private static StrokeNodeLimits NodeLimits => new(RoadRulesOfData.Rules.MinNodeSpacingMm, Width, Limits);

    private static void AssertPart(PlanPartClass expected, PlanPart part)
    {
        Assert.Equal(expected, part.Class);
        if (expected == PlanPartClass.NotBuildable)
        {
            Assert.All(part.Reasons, reason => Assert.Equal(RoadPlanReasons.MinRadius, reason.Code));
            Assert.All(part.Reasons, reason => Assert.Equal(MinRadiusMm, reason.Parameters[1]));
        }
    }

    private static IReadOnlyList<PlanPart> PartsOf(params Stroke[] sections)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(RoadRulesOfData.Rules).Evaluate(
            new RoadPlan([.. sections.Select(stroke => new RoadPlanSection(stroke, Width))]),
            new RoadTestWorld(new RoadTestNetwork(), TestTerrain.Flat), evaluation);

        return [.. evaluation.Parts];
    }
}
