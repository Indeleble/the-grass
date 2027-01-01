using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

// Story 050: the plan of the tool keeps the arcs and the anchors of each stroke, and undoes one click at a time
// (tools rules 6 and 11; ADR-0016 D2 and D3).
public class PlanArcsAndAnchorsTests
{
    private const int MinSpacingMm = 2_000;
    private const int WidthMm = 2_000;
    private const int DirtType = 0;

    private static readonly Anchor NodeSeven = new(AnchorKind.Node, 7);
    private static readonly Anchor SegmentNine = new(AnchorKind.Segment, 9);
    private static readonly PlanSpan Line = new(default);
    private static readonly PlanSpan AdjustedArc = new(new Primitive(2_000), IsAdjusted: true);

    private readonly ToolPlan _plan = new(MinSpacingMm);

    // CA-H050-1: a stroke of points alone is as it was: no anchors, and a line between each two.
    [Fact]
    public void AStrokeOfPointsAlone_HasALineBetweenEachTwoAndNoAnchors()
    {
        _plan.PlacePoint(0, 0);
        _plan.PlacePoint(10, 0);
        _plan.PlacePoint(10, 10);
        _plan.FinishStroke();

        var stroke = Assert.Single(_plan.Strokes);
        Assert.Equal([default, default, default], stroke.Anchors);
        Assert.Equal([Line, Line], stroke.Spans);
        Assert.False(stroke.HasArcs);
    }

    // CA-H050-1 and 2: the finished stroke keeps the anchor of each point and the arc with its sagitta and mark.
    [Fact]
    public void AFinishedStroke_KeepsTheAnchorsAndTheArcsAsPlaced()
    {
        Assert.Null(_plan.PlacePoint(0, 0, NodeSeven));
        Assert.Null(_plan.PlaceArc(10, 0, AdjustedArc, SegmentNine));
        Assert.Null(_plan.PlacePoint(20, 0));
        _plan.FinishStroke();

        var stroke = Assert.Single(_plan.Strokes);
        Assert.Equal([new Mm2(0, 0), new Mm2(10_000, 0), new Mm2(20_000, 0)], stroke.Points);
        Assert.Equal([NodeSeven, SegmentNine, default], stroke.Anchors);
        Assert.Equal([AdjustedArc, Line], stroke.Spans);
        Assert.True(stroke.HasArcs);
    }

    // CA-H050-2: the end of the arc is rounded to the millimetre once, like a point.
    [Fact]
    public void TheEndOfAnArc_IsRoundedToTheMillimetreOnce()
    {
        _plan.PlacePoint(0, 0);

        _plan.PlaceArc(10.0004, -0.0005, AdjustedArc);

        Assert.Equal(new Mm2(10_000, -1), _plan.CurrentStroke[^1]);
    }

    // CA-H050-2: an arc ending too close to the last point is turned down, as a point is.
    [Fact]
    public void AnArcEndingTooCloseToTheLastPoint_IsTurnedDownWithTheNodeSpacing()
    {
        _plan.PlacePoint(0, 0);
        var version = _plan.Version;

        Assert.Equal(JunctionLimits.NodeSpacingReason, _plan.PlaceArc(1.999, 0, new PlanSpan(new Primitive(100))));

        Assert.Single(_plan.CurrentStroke);
        Assert.Equal(version, _plan.Version);
    }

    [Fact]
    public void AnArc_WithNoStrokeInProgress_CannotStart() =>
        Assert.Throws<InvalidOperationException>(() => _plan.PlaceArc(10, 0, AdjustedArc));

    // Over half a turn an arc has to be split before it is placed (ADR-0016 D3).
    [Fact]
    public void AnArcOverHalfATurn_IsNotPlaced()
    {
        _plan.PlacePoint(0, 0);

        Assert.Throws<ArgumentOutOfRangeException>(() => _plan.PlaceArc(10, 0, new PlanSpan(new Primitive(5_001))));
    }

    // CA-H050-3: undoing takes the whole arc back in one step and redoing brings it again.
    [Fact]
    public void UndoingAnArc_TakesItBackWhole_AndRedoingBringsItAgain()
    {
        _plan.PlacePoint(0, 0, NodeSeven);
        _plan.PlaceArc(10, 0, AdjustedArc, SegmentNine);

        _plan.Undo();

        Assert.Equal([new Mm2(0, 0)], _plan.CurrentStroke);
        Assert.Equal([NodeSeven], _plan.CurrentPlanStroke!.Anchors);
        Assert.Empty(_plan.CurrentPlanStroke.Spans);

        _plan.Redo();

        Assert.Equal([NodeSeven, SegmentNine], _plan.CurrentPlanStroke!.Anchors);
        Assert.Equal([AdjustedArc], _plan.CurrentPlanStroke.Spans);
    }

    // CA-H050-3: stepping back a point also takes the whole arc (one step per click, rule 6).
    [Fact]
    public void SteppingBackAPoint_TakesTheWholeArc()
    {
        _plan.PlacePoint(0, 0);
        _plan.PlaceArc(10, 0, AdjustedArc);

        Assert.True(_plan.TryStepBack());

        Assert.Equal([new Mm2(0, 0)], _plan.CurrentStroke);
        Assert.Empty(_plan.CurrentPlanStroke!.Spans);
    }

    // CA-H050-3: undoing the end of a stroke gives it back in progress with its arcs and anchors.
    [Fact]
    public void UndoingTheEndOfAStroke_GivesItBackWithItsArcsAndAnchors()
    {
        _plan.PlacePoint(0, 0, NodeSeven);
        _plan.PlaceArc(10, 0, AdjustedArc);
        _plan.FinishStroke();

        _plan.Undo();

        Assert.Equal([NodeSeven, default], _plan.CurrentPlanStroke!.Anchors);
        Assert.Equal([AdjustedArc], _plan.CurrentPlanStroke.Spans);
    }

    // CA-H050-4: the view evaluates the stroke in progress with its arcs and anchors.
    [Fact]
    public void TheStrokesSeen_CarryTheArcsAndAnchorsOfTheStrokeInProgress()
    {
        _plan.PlacePoint(0, 0, NodeSeven);
        _plan.PlaceArc(10, 0, AdjustedArc);

        var current = PlanConfirmation.StrokesSeen(_plan)[^1];

        Assert.Equal([NodeSeven, default], current.Anchors);
        Assert.Equal([AdjustedArc], current.Spans);
    }

    // CA-H050-5: a stroke with an arc goes as it was placed, in curve mode, with the anchor of each point; the arc and
    // the line that follows it, each in its section (story 079).
    [Fact]
    public void AStrokeWithAnArc_IsSentAsPlacedInCurveMode_WithItsAnchors()
    {
        _plan.PlacePoint(0, 0, NodeSeven);
        _plan.PlaceArc(10, 0, AdjustedArc);
        _plan.PlacePoint(20, 0, SegmentNine);
        _plan.FinishStroke();
        _plan.PlacePoint(0, 20, NodeSeven);
        _plan.PlacePoint(10, 20, SegmentNine);
        _plan.FinishStroke();

        var assembled = Assembler().Assemble(_plan.Strokes);

        Assert.Equal([RoadPlanMode.Curve, RoadPlanMode.Curve, RoadPlanMode.Straight], assembled.PlanModes);
        var (arc, line) = (assembled.Plan.Sections[0].Stroke, assembled.Plan.Sections[1].Stroke);
        Assert.Equal((new Primitive(2_000), default), (Assert.Single(arc.Primitives.ToArray()), Assert.Single(line.Primitives.ToArray())));
        Assert.Equal([NodeSeven, default], arc.Points.ToArray().Select(point => point.Anchor));
        Assert.Equal([default, SegmentNine], line.Points.ToArray().Select(point => point.Anchor));
        Assert.Equal([[true], [false], [false]], assembled.AdjustedParts.Select(parts => parts.ToArray()));
        Assert.Equal(
            [NodeSeven, SegmentNine], assembled.Plan.Sections[2].Stroke.Points.ToArray().Select(point => point.Anchor));
    }

    // CA-H050-5: rounding a straight stroke keeps the anchors of the points that stay.
    [Fact]
    public void ARoundedStraightStroke_KeepsTheAnchorsOfItsEnds()
    {
        _plan.PlacePoint(0, 0, NodeSeven);
        _plan.PlacePoint(10, 0);
        _plan.PlacePoint(10, 10, SegmentNine);
        _plan.FinishStroke();

        var sections = Assembler().Assemble(_plan.Strokes).Plan.Sections;

        Assert.Contains(sections, section => section.Stroke.Primitives.ToArray().Any(primitive => primitive.SagittaMm != 0));
        Assert.Equal(NodeSeven, sections[0].Stroke.Points[0].Anchor);
        Assert.Equal(SegmentNine, sections[^1].Stroke.Points[^1].Anchor);
    }

    // CA-H050-5: the query and the confirmation carry the same strokes, arcs and anchors included.
    [Fact]
    public void WhatIsSeenWhileDrawing_IsWhatIsConfirmed()
    {
        _plan.PlacePoint(0, 0, NodeSeven);
        _plan.PlaceArc(10, 0, AdjustedArc);
        var seen = Assembler().Assemble(PlanConfirmation.StrokesSeen(_plan)).Plan.Sections[0].Stroke;

        _plan.FinishStroke();
        var confirmed = Assembler().Assemble(_plan.Strokes).Plan.Sections[0].Stroke;

        Assert.Equal(seen.Points.ToArray(), confirmed.Points.ToArray());
        Assert.Equal(seen.Primitives.ToArray(), confirmed.Primitives.ToArray());
    }

    // CA-H050-5 and CU-03: a road along arcs of 10 m and of 5.5 m, with a straight road ending at a point of each,
    // inside and outside, makes a clean junction of three branches.
    [Theory]
    [InlineData(10_000, -1)]
    [InlineData(10_000, 1)]
    [InlineData(5_500, -1)]
    [InlineData(5_500, 1)]
    public void ARoadEndingOnAPointOfAnArc_MakesACleanJunction(int radiusMm, int side)
    {
        var node = new Mm2(100_000, 100_000);
        var sagitta = (int)Math.Round(radiusMm * (1 - Math.Cos(Math.PI / 4)));
        var arc = new PlanSpan(new Primitive(sagitta));
        _plan.PlacePoint(Metres(node.X + radiusMm), Metres(node.Z - radiusMm));
        _plan.PlaceArc(Metres(node.X), Metres(node.Z), arc);
        _plan.PlaceArc(Metres(node.X - radiusMm), Metres(node.Z - radiusMm), arc);
        _plan.FinishStroke();
        _plan.PlacePoint(Metres(node.X), Metres(node.Z));
        _plan.PlacePoint(Metres(node.X), Metres(node.Z + (side * 4_000)));
        _plan.FinishStroke();

        var plan = Assembler().Assemble(_plan.Strokes).Plan;
        var pieces = RoadPlanPieces.Of(plan, new NoNetwork(), new PieceRules());

        Assert.Single(pieces.Pieces, piece => piece.Kind == RoadPieceKind.Junction);
    }

    // CA-H050-6: from its end, a stroke opens again as it was, in one step.
    [Fact]
    public void ReopeningAStrokeByItsEnd_PutsItInProgressAsItWas()
    {
        var stroke = LineArcLine();

        _plan.Reopen(stroke, StrokeEnd.End);

        Assert.Equal(PlanState.Drawing, _plan.State);
        Assert.Empty(_plan.Strokes);
        Assert.Equal(stroke.Points, _plan.CurrentStroke);
        Assert.Equal(stroke.Anchors, _plan.CurrentPlanStroke!.Anchors);
        Assert.Equal(stroke.Spans, _plan.CurrentPlanStroke.Spans);
    }

    // CA-H050-6: from its start it is reversed, each arc bending the other way.
    [Fact]
    public void ReopeningAStrokeByItsStart_ReversesItsPointsAnchorsAndArcs()
    {
        var stroke = LineArcLine();

        _plan.Reopen(stroke, StrokeEnd.Start);

        var current = _plan.CurrentPlanStroke!;
        Assert.Equal(stroke.Points.Reverse(), current.Points);
        Assert.Equal([SegmentNine, default, default, NodeSeven], current.Anchors);
        Assert.Equal([Line, new PlanSpan(new Primitive(-2_000), IsAdjusted: true), Line], current.Spans);
    }

    // CA-H050-6: the reversed stroke draws the same road (± tolerancia_geometrica_m).
    [Fact]
    public void AReversedStroke_HasTheSameFootprint()
    {
        var stroke = LineArcLine();
        var before = Assembler().Assemble(_plan.Strokes).Plan;

        _plan.Reopen(stroke, StrokeEnd.Start);
        _plan.FinishStroke();

        var after = Assembler().Assemble(_plan.Strokes).Plan;
        var forwards = before.Sections.SelectMany(section => Axis(section.Stroke)).ToList();
        var backwards = after.Sections.SelectMany(section => Axis(section.Stroke)).Reverse().ToList();
        Assert.Equal(forwards.Count, backwards.Count);
        for (var i = 0; i < forwards.Count; i++)
        {
            Assert.True(
                Math.Abs(forwards[i].X - backwards[i].X) <= TestStrokeLimits.ToleranceMm
                && Math.Abs(forwards[i].Z - backwards[i].Z) <= TestStrokeLimits.ToleranceMm,
                $"{forwards[i]} against {backwards[i]}");
        }
    }

    // CA-H050-6: undoing right after reopening gives back the finished stroke as it was, in its place.
    [Fact]
    public void UndoingAReopening_GivesBackTheFinishedStrokeInItsPlace()
    {
        var stroke = LineArcLine();
        _plan.PlacePoint(0, 50);
        _plan.PlacePoint(10, 50);
        _plan.FinishStroke();

        _plan.Reopen(stroke, StrokeEnd.Start);
        _plan.Undo();

        Assert.Equal(PlanState.Planned, _plan.State);
        Assert.Same(stroke, _plan.Strokes[0]);
        Assert.Equal(2, _plan.Strokes.Count);
        Assert.Equal([Line, AdjustedArc, Line], _plan.Strokes[0].Spans);

        _plan.Redo();

        Assert.Equal([SegmentNine, default, default, NodeSeven], _plan.CurrentPlanStroke!.Anchors);
    }

    // CA-H050-6: stepping back a point right after reopening undoes the reopening, the last click.
    [Fact]
    public void SteppingBackRightAfterReopening_UndoesTheReopening()
    {
        var stroke = LineArcLine();

        _plan.Reopen(stroke, StrokeEnd.End);

        Assert.True(_plan.TryStepBack());
        Assert.Same(stroke, Assert.Single(_plan.Strokes));
        Assert.Empty(_plan.CurrentStroke);
    }

    [Fact]
    public void Reopening_WhileDrawing_OrAStrokeOfAnotherPlan_IsNotAllowed()
    {
        var stroke = LineArcLine();
        var other = new PlanStroke([new Mm2(0, 0), new Mm2(10_000, 0)]);

        Assert.Throws<ArgumentException>(() => _plan.Reopen(other, StrokeEnd.End));
        _plan.PlacePoint(0, 80);
        Assert.Throws<InvalidOperationException>(() => _plan.Reopen(stroke, StrokeEnd.End));
    }

    // A line, an arc and a line, with an anchor at each end.
    private PlanStroke LineArcLine()
    {
        _plan.PlacePoint(0, 0, NodeSeven);
        _plan.PlacePoint(10, 0);
        _plan.PlaceArc(20, 0, AdjustedArc);
        _plan.PlacePoint(30, 0, SegmentNine);
        _plan.FinishStroke();

        return _plan.Strokes[^1];
    }

    // The vertices of the axis of a stroke, each arc sampled as the evaluator samples it.
    private static List<Mm2> Axis(Stroke stroke)
    {
        var axis = new List<Mm2> { stroke.Points[0].Position };
        Span<Mm2> vertices = stackalloc Mm2[256];
        for (var i = 0; i < stroke.Primitives.Length; i++)
        {
            var count = ArcSampling.WriteVertices(
                stroke.Points[i].Position, stroke.Points[i + 1].Position, stroke.Primitives[i].SagittaMm, vertices);
            axis.AddRange(vertices[1..count].ToArray());
        }

        return axis;
    }

    private static RoadPlanAssembler Assembler() => new(WidthMm, DirtType, TestStrokeLimits.Dirt);

    private static double Metres(long millimetres) => millimetres / 1_000.0;
}
