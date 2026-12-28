using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>
/// Story tools 079: the plan of the tool carries one section between each two nodes, those of the curves it makes
/// included (rule 11; ADR-0016 D3, note of 2026-12-21).
/// </summary>
public class PlanCurveNodesTests
{
    private const int SpacingMm = 2_000;
    private const string PlanId = "plan";

    private readonly ToolPlan _plan = new(SpacingMm);

    // CA-H079-1, CU-05: the start and the end of the arc are nodes.
    [Fact]
    public void AKinkOf90Degrees_IsALineAnArcAndALine_OnlyTheArcAdjusted()
    {
        var assembled = Assemble(Turned(90));

        Assert.Equal([[0], [1], [0]], ArcsOf(assembled));
        Assert.Equal([[false], [true], [false]], assembled.AdjustedParts.Select(parts => parts.ToArray()));
        Assert.Equal([RoadPlanMode.Straight, RoadPlanMode.Straight, RoadPlanMode.Straight], assembled.PlanModes);
        // The arc of radius 3 m, a millimetre longer so that its rounded sagitta is not under the minimum radius.
        Assert.Equal([new Mm2(0, 0), new Mm2(16_999, 0), new Mm2(20_000, 3_001)], assembled.SectionStarts);
        Assert.Equal([0, 0, 0], assembled.SectionStrokes);
        AssertInARow(assembled);
    }

    // CA-H079-1: an arc with a chord under the spacing has one node, in its middle.
    [Fact]
    public void AKinkOf30Degrees_IsTwoSectionsThatMeetInTheMiddleOfTheArc()
    {
        var assembled = Assemble(Turned(30));

        Assert.Equal([[0, 1], [1, 0]], ArcsOf(assembled));
        Assert.Equal([[false, true], [true, false]], assembled.AdjustedParts.Select(parts => parts.ToArray()));
        var whole = StraightStroke.Round([.. Turned(30).Points], WidthMm, TestStrokeLimits.Dirt)!.Stroke;
        var arc = Enumerable.Range(0, whole.Primitives.Length).Single(i => whole.Primitives[i].SagittaMm != 0);
        var halves = ArcSampling.Halve(
            whole.Points[arc].Position, whole.Points[arc + 1].Position, whole.Primitives[arc].SagittaMm, TestStrokeLimits.MinRadiusMm);
        Assert.Equal([new Mm2(0, 0), halves.Middle], assembled.SectionStarts);
        AssertInARow(assembled);
    }

    // CA-H079-2: the engaged click splits the rounding, each side is split at its curves, and only the click is anchored.
    [Fact]
    public void AnEngagedKink_KeepsItsAnchor_AndTheNodesOfTheCurvesHaveNone()
    {
        var node = new Anchor(AnchorKind.Node, 7);
        var engaged = new Mm2(20_000, 20_000);
        var stroke = new PlanStroke(
            [new(0, 0), new(20_000, 0), engaged, new(40_000, 20_000), new(40_000, 40_000)],
            [default, default, node, default, default],
            Enumerable.Repeat(default(PlanSpan), 4));

        var assembled = Assemble(stroke);

        Assert.Equal([[0], [1], [0], [0], [1], [0]], ArcsOf(assembled));
        var anchored = PointsOf(assembled).Where(point => point.Anchor.Kind != AnchorKind.None).ToList();
        Assert.Equal([new StrokePoint(engaged, node), new StrokePoint(engaged, node)], anchored);
        AssertInARow(assembled);
    }

    // CA-H079-3: two arcs that meet the spacing away from both ends of the stroke are two sections.
    [Theory]
    [InlineData(2_000, 2)]
    [InlineData(1_999, 1)]
    public void TwoArcsInCurveMode_AreSplitWhereTheyMeet_UnlessAClickIsCloser(int firstChordMm, int expected)
    {
        var arc = new PlanSpan(new Primitive(100), IsAdjusted: true);
        var stroke = new PlanStroke(
            [new(0, 0), new(firstChordMm, 0), new(firstChordMm + 10_000, 0)],
            new Anchor[3],
            [arc with { Join = CurveJoin.AtEnd }, arc with { Join = CurveJoin.AtStart }]);

        var assembled = Assemble(stroke);

        Assert.Equal(expected, assembled.Plan.Sections.Length);
        Assert.All(assembled.PlanModes, mode => Assert.Equal(RoadPlanMode.Curve, mode));
        Assert.Equal(2, assembled.AdjustedParts.Sum(parts => parts.Length));
        Assert.All(assembled.AdjustedParts.SelectMany(parts => parts), Assert.True);
        AssertInARow(assembled);
    }

    // CA-H079-1: the parts of the plan go with their stroke, and each has its mode and where it starts.
    [Fact]
    public void SeveralStrokes_KeepTheirOrderAndTheirSections()
    {
        var line = new PlanStroke([new(0, 60_000), new(10_000, 60_000)]);
        var farther = new PlanStroke(Turned(30).Points.Select(point => new Mm2(point.X, point.Z + 90_000)));

        var assembled = Assemble(Turned(90), line, farther);

        Assert.Equal([0, 0, 0, 1, 2, 2], assembled.SectionStrokes);
        Assert.Equal(6, assembled.PlanModes.Length);
        Assert.Equal(assembled.Plan.Sections.Select(section => section.Stroke.Points[0].Position), assembled.SectionStarts);
    }

    // CA-H079-5: what is seen while drawing is what is confirmed, section by section.
    [Fact]
    public void WhatIsSeenWhileDrawing_HasTheSectionsOfWhatIsConfirmed()
    {
        Place(Turned(90));
        var seen = Assembler().Assemble(PlanConfirmation.StrokesSeen(_plan));

        _plan.FinishStroke();
        var confirmed = Assembler().Assemble(_plan.Strokes);

        Assert.Equal(3, confirmed.Plan.Sections.Length);
        Assert.Equal(PointsOf(seen), PointsOf(confirmed));
        Assert.Equal(ArcsOf(seen), ArcsOf(confirmed));
    }

    // CA-H079-6: of the plan of CA-83 (39 clicks, each bend with one node in its middle) with the cursor moving, only
    // the section the click changes and the new one are without a class.
    [Fact]
    public void TheGhostOfThePlanOfCA83_KeepsTheClassOfAllButTheLastTwoSections()
    {
        const int Clicks = 39;
        for (var i = 0; i < Clicks; i++)
        {
            _plan.PlacePoint(100 + (i * 25.6), 100 + (i % 2 * 4.5));
        }

        var placed = Assembler().Assemble(PlanConfirmation.StrokesSeen(_plan)).Plan.Sections.Length;
        var evaluation = new PlanEvaluation();
        for (var i = 0; i < placed; i++)
        {
            evaluation.AddPart(PlanPartClass.Buildable);
        }

        var model = new PlanMarkModel(_plan, new PieceRules(), InlinePreviewWorker.Instance);
        model.Show(PreviewResult.Success(PlanId, _plan.Version, 0, evaluation));
        foreach (var cursor in new Mm2[] { new(1_098_400, 104_500), new(1_097_000, 102_000) })
        {
            model.Follow(new MagnetResult(cursor, default, MagnetTarget.None) { PointIndex = -1 }, null);

            var pieces = Assert.IsType<PlanGhost>(model.Ghost).Pieces.Pieces;
            Assert.Equal(Clicks, pieces.Length);
            // Each has half an arc the tool opened to the minimum radius.
            Assert.Equal(Clicks - 2, pieces.Count(piece => piece.Class == PlanMarkClass.Adjusted));
            Assert.Equal(2, pieces.Count(piece => piece.Class == PlanMarkClass.Unknown));
        }
    }

    // CA-H079-6: a stroke opened again by its start has the same nodes.
    [Fact]
    public void AStrokeReopenedByItsStart_HasTheSameNodes()
    {
        foreach (var degrees in new[] { 30, 45, 90 })
        {
            var plan = new ToolPlan(SpacingMm);
            foreach (var point in Turned(degrees).Points)
            {
                plan.PlacePoint(point.X / 1000.0, point.Z / 1000.0);
            }

            plan.FinishStroke();
            var before = NodesOf(Assembler().Assemble(plan.Strokes));

            plan.Reopen(plan.Strokes[0], StrokeEnd.Start);
            var after = NodesOf(Assembler().Assemble(PlanConfirmation.StrokesSeen(plan)));

            Assert.True(before.Count > 2);
            Assert.Equal(before, after.AsEnumerable().Reverse());
        }
    }

    private const int WidthMm = 1_500;

    // 20 m to the east and 20 m more, turned that much towards the south.
    private static PlanStroke Turned(double degrees)
    {
        var radians = degrees * Math.PI / 180;

        return new([
            new(0, 0), new(20_000, 0),
            new(20_000 + (int)Math.Round(20_000 * Math.Cos(radians)), (int)Math.Round(20_000 * Math.Sin(radians)))]);
    }

    private void Place(PlanStroke stroke)
    {
        foreach (var point in stroke.Points)
        {
            _plan.PlacePoint(point.X / 1000.0, point.Z / 1000.0);
        }
    }

    private static RoadPlanAssembler Assembler() => new(WidthMm, typeId: 0, TestStrokeLimits.Dirt);

    private static AssembledRoadPlan Assemble(params PlanStroke[] strokes) => Assembler().Assemble(strokes);

    // For each section, 1 for each of its arcs and 0 for each of its lines.
    private static int[][] ArcsOf(AssembledRoadPlan assembled) => [.. assembled.Plan.Sections.Select(
        section => section.Stroke.Primitives.ToArray().Select(primitive => primitive.SagittaMm != 0 ? 1 : 0).ToArray())];

    private static List<StrokePoint> PointsOf(AssembledRoadPlan assembled) =>
        [.. assembled.Plan.Sections.SelectMany(section => section.Stroke.Points.ToArray())];

    private static List<Mm2> NodesOf(AssembledRoadPlan assembled) =>
        [assembled.SectionStarts[0], .. assembled.Plan.Sections.Select(section => section.Stroke.Points[^1].Position)];

    private static void AssertInARow(AssembledRoadPlan assembled)
    {
        var sections = assembled.Plan.Sections;
        Assert.All(sections.Zip(sections.Skip(1)), pair => Assert.Equal(pair.First.Stroke.Points[^1], pair.Second.Stroke.Points[0]));
    }
}
