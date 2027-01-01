using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story 041: the mark of a stroke gathers all its sections, and says what the tool adjusted in it.</summary>
public class PlanMarkStrokesTests
{
    private const int NodeSpacingMm = 100;
    private const string PlanId = "plan";
    private const string Calculating = "tools.status.calculating";

    // The first stroke passes through a point of the second, so it is two sections (CA-H043-5c).
    private static readonly (double, double)[] SplitStroke = [(80, 100), (100, 100), (120, 100)];
    private static readonly (double, double)[] OtherStroke = [(100, 100), (100, 130)];

    // A right angle is a line, the arc the tool opens and a line, each in its section (story 079).
    private static readonly (double, double)[] Kink = [(80, 100), (90, 100), (90, 110)];

    [Fact]
    public void AMark_TakesTheWorstClassOfAllTheSectionsOfItsStroke_AndNotThoseOfAnother()
    {
        var plan = PlanOf(SplitStroke, OtherStroke);
        var model = ModelOf(plan);
        var evaluation = EvaluationOf(
            (PlanPartClass.Buildable, []),
            (PlanPartClass.NotBuildable, [RoadPlanReasons.SlopeTooSteep]),
            (PlanPartClass.Buildable, []));

        model.Show(Success(plan, evaluation));

        Assert.Equal([PlanMarkClass.NotBuildable, PlanMarkClass.Buildable], model.Marks.Select(mark => mark.Class));
        Assert.Equal(["tools.class.not_buildable", "tools.reason.slope_too_steep"], Keys(model.Marks[0]));
        Assert.Equal(["tools.class.buildable"], Keys(model.Marks[1]));
    }

    [Fact]
    public void AMark_GathersTheReasonsOfItsSections_EachOnce()
    {
        var plan = PlanOf(SplitStroke, OtherStroke);
        var model = ModelOf(plan);
        var evaluation = EvaluationOf(
            (PlanPartClass.Adjusted, [RoadPlanReasons.TerrainAdjustment]),
            (PlanPartClass.NotBuildable, [RoadPlanReasons.TerrainAdjustment, RoadPlanReasons.SlopeTooSteep]),
            (PlanPartClass.Buildable, []));

        model.Show(Success(plan, evaluation));

        Assert.Equal(
            ["tools.class.not_buildable", "tools.reason.terrain_adjustment", "tools.reason.slope_too_steep"],
            Keys(model.Marks[0]));
    }

    // CA-H041-1 (pruebas.md CA-10): the kink the tool opened to the minimum radius, which the evaluator takes as built.
    [Theory]
    [InlineData(PlanPartClass.Buildable, PlanMarkClass.Adjusted, "tools.class.adjusted")]
    [InlineData(PlanPartClass.NotBuildable, PlanMarkClass.NotBuildable, "tools.class.not_buildable")]
    public void AStrokeWithAKinkOpenedToTheMinimumRadius_IsAdjustedOrWorse(
        PlanPartClass evaluated, PlanMarkClass expected, string classKey)
    {
        var plan = PlanOf(Kink, [(80, 130), (90, 130)]);
        var model = ModelOf(plan);

        model.Show(Success(plan, EvaluationOf(
            (PlanPartClass.Buildable, []), (evaluated, []), (PlanPartClass.Buildable, []), (PlanPartClass.Buildable, []))));

        Assert.Equal(expected, model.Marks[0].Class);
        Assert.Equal([classKey, "tools.reason.min_radius"], Keys(model.Marks[0]));
        Assert.Equal(["tools.class.buildable"], Keys(model.Marks[1]));
    }

    [Fact]
    public void TheMinimumRadiusTheEvaluatorAlreadyGives_IsSaidOnce()
    {
        var plan = PlanOf(Kink);
        var model = ModelOf(plan);

        model.Show(Success(plan, EvaluationOf(
            (PlanPartClass.Buildable, []), (PlanPartClass.NotBuildable, [RoadPlanReasons.MinRadius]), (PlanPartClass.Buildable, []))));

        Assert.Equal(["tools.class.not_buildable", "tools.reason.min_radius"], Keys(model.Marks[0]));
    }

    // CA-H041-1, the 051 side: the arc the tool itself resolved and adjusted.
    [Fact]
    public void AStrokeWithAnArcTheToolAdjusted_IsAdjusted()
    {
        var plan = new ToolPlan(NodeSpacingMm);
        plan.PlacePoint(80, 100);
        plan.PlaceArc(90, 100, new PlanSpan(new Primitive(2_000), IsAdjusted: true));
        plan.FinishStroke();
        var model = ModelOf(plan);

        model.Show(Success(plan, EvaluationOf((PlanPartClass.Buildable, []))));

        Assert.Equal(PlanMarkClass.Adjusted, model.Marks[0].Class);
        Assert.Equal(["tools.class.adjusted", "tools.reason.min_radius"], Keys(model.Marks[0]));
    }

    // CA-H068b2-1: the smallest case of the 068b, two kinks with no room: both arcs go under the minimum radius, so the
    // radius is not what limits them and the label must not say it.
    [Fact]
    public void AStrokeWithTwoKinksTooCloseForTheMinimumRadius_IsAdjusted_AndDoesNotNameTheRadius()
    {
        var plan = PlanOf([(100, 100), (120, 100), (106, 110), (126, 110)]);
        var model = ModelOf(plan);

        model.Show(Success(plan, AllBuildable(8)));

        Assert.Equal(PlanMarkClass.Adjusted, model.Marks[0].Class);
        Assert.Equal(["tools.class.adjusted"], Keys(model.Marks[0]));
    }

    // CA-H068b2-2: the first kink has room and is opened to the minimum radius, though the next two do not.
    [Fact]
    public void AStrokeWithAKinkAtTheMinimumRadiusBesideTwoWithoutRoom_StillNamesTheRadius()
    {
        var plan = PlanOf([(100, 80), (100, 100), (120, 100), (106, 110), (126, 110)]);
        var model = ModelOf(plan);

        model.Show(Success(plan, AllBuildable(10)));

        Assert.Equal(["tools.class.adjusted", "tools.reason.min_radius"], Keys(model.Marks[0]));
    }

    // CA-H068b2-3: what the evaluator says is said, whatever the tool did.
    [Fact]
    public void TheMinimumRadiusTheEvaluatorGivesForKinksWithoutRoom_IsStillSaid()
    {
        var plan = PlanOf([(100, 100), (120, 100), (106, 110), (126, 110)]);
        var model = ModelOf(plan);
        var parts = Enumerable.Repeat((PlanPartClass.NotBuildable, new[] { RoadPlanReasons.MinRadius }), 8);

        model.Show(Success(plan, EvaluationOf([.. parts])));

        Assert.Equal(["tools.class.not_buildable", "tools.reason.min_radius"], Keys(model.Marks[0]));
    }

    // Rule 3: what is adjusted is drawn in that state, so its pieces say what its mark says.
    [Fact]
    public void ThePiecesOfAnAdjustedSection_AreAdjusted_AndThoseOfAnotherAreNot()
    {
        var plan = PlanOf(Kink, [(80, 130), (90, 130)]);
        var model = ModelOf(plan);

        model.Show(Success(plan, AllBuildable(4)));

        Assert.Equal(
            [PlanMarkClass.Buildable, PlanMarkClass.Buildable, PlanMarkClass.Buildable, PlanMarkClass.Adjusted],
            model.Pieces.Pieces.Select(piece => piece.Class).Order());
    }

    [Fact]
    public void WithTheGhost_ThePlacedAdjustedSection_StaysAdjusted()
    {
        var plan = PlanOf(Kink);
        plan.PlacePoint(80, 130);
        var model = ModelOf(plan);
        model.Show(Success(plan, AllBuildable(3)));

        model.Follow(new MagnetResult(new Mm2(90_000, 130_000), default, MagnetTarget.None) { PointIndex = -1 }, null);

        var classed = model.Ghost!.Pieces.Pieces
            .Select(piece => piece.Class)
            .Where(pieceClass => pieceClass != PlanMarkClass.Unknown)
            .ToList();
        Assert.Equal([PlanMarkClass.Buildable, PlanMarkClass.Buildable, PlanMarkClass.Adjusted], classed.Order());
    }

    // CA-H041-2: regression, the mark keeps the clicks and not the rounded axis.
    [Fact]
    public void AnAdjustedMark_CoversTheOriginalStroke()
    {
        var plan = PlanOf(Kink);
        var model = ModelOf(plan);

        model.Show(Success(plan, AllBuildable(3)));

        Assert.Equal([new Vector2(80, 100), new Vector2(90, 100), new Vector2(90, 110)], model.Marks[0].Metres);
    }

    // The cut is made in the worker: until that of this version arrives, no stroke takes the class of another.
    [Fact]
    public void WithoutTheCutOfThisVersion_TheMarksAreCalculating_AndTakeTheirClassWhenItArrives()
    {
        var worker = new ManualWorker();
        var plan = PlanOf(SplitStroke, OtherStroke);
        var model = new PlanMarkModel(plan, new PieceRules(), worker);
        var evaluation = EvaluationOf(
            (PlanPartClass.Buildable, []), (PlanPartClass.NotBuildable, []), (PlanPartClass.Buildable, []));
        model.Show(Success(plan, evaluation));

        Assert.All(model.Marks, mark => Assert.Equal([Calculating], Keys(mark)));

        worker.RunNext();

        Assert.Equal([PlanMarkClass.NotBuildable, PlanMarkClass.Buildable], model.Marks.Select(mark => mark.Class));
    }

    // The pieces could not be cut, but the plan was assembled: the marks still know their sections.
    [Fact]
    public void AFailedCutOfThePieces_DoesNotLeaveTheMarksWithoutClass()
    {
        var plan = PlanOf(SplitStroke, OtherStroke);
        var model = new PlanMarkModel(plan, new FailingPieceRules(), InlinePreviewWorker.Instance);
        var evaluation = EvaluationOf(
            (PlanPartClass.Buildable, []), (PlanPartClass.NotBuildable, []), (PlanPartClass.Buildable, []));

        model.Show(Success(plan, evaluation));

        Assert.Equal([PlanMarkClass.NotBuildable, PlanMarkClass.Buildable], model.Marks.Select(mark => mark.Class));
        Assert.NotNull(model.PiecesFailure);
    }

    // Without the sections no mark can take a class: they say the query failed, not that it is still calculating.
    [Fact]
    public void AFailedAssemblyOfThePlan_SaysTheQueryFailed()
    {
        // A plan given back is taken as it is, and no stroke can be made of an arc longer than half a circle.
        var plan = new ToolPlan(NodeSpacingMm);
        plan.Return([new PlanStroke(
            [new Mm2(80_000, 100_000), new Mm2(90_000, 100_000)],
            [default, default],
            [new PlanSpan(new Primitive(20_000))])]);
        var model = ModelOf(plan);

        model.Show(Success(plan, EvaluationOf((PlanPartClass.Buildable, []))));

        Assert.Equal(["tools.status.query_failed"], Keys(model.Marks[0]));
        Assert.NotNull(model.PiecesFailure);
    }

    private static PlanMarkModel ModelOf(ToolPlan plan) => new(plan, new PieceRules(), InlinePreviewWorker.Instance);

    private static ToolPlan PlanOf(params (double X, double Z)[][] strokes)
    {
        var plan = new ToolPlan(NodeSpacingMm);
        foreach (var stroke in strokes)
        {
            foreach (var (x, z) in stroke)
            {
                plan.PlacePoint(x, z);
            }

            plan.FinishStroke();
        }

        return plan;
    }

    private static PlanEvaluation AllBuildable(int sections) =>
        EvaluationOf([.. Enumerable.Repeat((PlanPartClass.Buildable, Array.Empty<string>()), sections)]);

    private static PlanEvaluation EvaluationOf(params (PlanPartClass Class, string[] Reasons)[] parts)
    {
        var evaluation = new PlanEvaluation();
        foreach (var (partClass, reasons) in parts)
        {
            evaluation.AddPart(partClass, [.. reasons.Select(code => new PlanReason(code))]);
        }

        return evaluation;
    }

    private static PreviewResult Success(ToolPlan plan, PlanEvaluation evaluation) =>
        PreviewResult.Success(PlanId, plan.Version, 0, evaluation);

    private static List<string> Keys(PlanMark mark) => [.. mark.Texts.Select(key => key.Value)];
}
