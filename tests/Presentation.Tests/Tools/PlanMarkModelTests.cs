using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story 018a-2a: what the drawing of the plan shows, with no type of the simulation on its surface.</summary>
public class PlanMarkModelTests
{
    private const int NodeSpacingMm = 100;
    private const string PlanId = "plan";
    private const string MissingStatusKey = "tools.status.calculating";

    public static TheoryData<string> ReasonCodes
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var code in typeof(RoadPlanReasons)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(field => field.IsLiteral && field.FieldType == typeof(string))
                .Select(field => (string)field.GetRawConstantValue()!))
            {
                data.Add(code);
            }

            return data;
        }
    }

    // CA-H106-1: rules with types cut pieces, and whoever makes the model says in which worker.
    [Fact]
    public void AModelThatCutsPieces_IsRefusedWithNoWorker()
    {
        var refused = Assert.Throws<ArgumentNullException>(() => new PlanMarkModel(PlanOfStrokes(1), new PieceRules()));

        Assert.Equal("worker", refused.ParamName);
    }

    [Fact]
    public void ThePartsOfAResult_TakeTheirClassAndTheTextsOfTheirReasons()
    {
        var plan = PlanOfStrokes(2);
        var model = new PlanMarkModel(plan);
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.Buildable);
        evaluation.AddPart(PlanPartClass.NotBuildable, new PlanReason(RoadPlanReasons.SlopeTooSteep, 0, 0));

        model.Show(Success(plan, evaluation));

        Assert.Equal([PlanMarkClass.Buildable, PlanMarkClass.NotBuildable], model.Marks.Select(mark => mark.Class));
        Assert.Equal(["tools.class.buildable"], Keys(model.Marks[0]));
        Assert.Equal(["tools.class.not_buildable", "tools.reason.slope_too_steep"], Keys(model.Marks[1]));
    }

    [Fact]
    public void AMark_CoversItsStrokeInMetres()
    {
        var plan = PlanOfStrokes(1);
        var model = new PlanMarkModel(plan);
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.Adjusted);

        model.Show(Success(plan, evaluation));

        Assert.Equal([new Vector2(0, 0), new Vector2(10, 0)], model.Marks[0].Metres);
    }

    [Theory]
    [MemberData(nameof(ReasonCodes))]
    public void EveryReasonCodeOfTheEvaluator_HasItsOwnKey(string code)
    {
        var plan = PlanOfStrokes(1);
        var model = new PlanMarkModel(plan);
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.NotBuildable, new PlanReason(code));

        model.Show(Success(plan, evaluation));

        Assert.Equal($"tools.reason.{code}", Keys(model.Marks[0])[1]);
    }

    // Story herramientas-de-trazado 065a, CA-H065a-3: the loop whose end passes 1.5 m from its start is marked with
    // the text of self_overlap, not the unknown one.
    [Fact]
    public void ALoopPassingBesideItself_IsMarkedWithTheTextOfSelfOverlap()
    {
        var plan = PlanOfMetres([(0, 0), (20, 0), (20, 20), (0, 20), (0, 1.5)]);
        var model = new PlanMarkModel(plan);
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.NotBuildable, new PlanReason(RoadPlanReasons.SelfOverlap, 0));

        model.Show(Success(plan, evaluation));

        Assert.Contains("tools.reason.self_overlap", Keys(model.Marks[0]));
        Assert.DoesNotContain("tools.reason.unknown", Keys(model.Marks[0]));
    }

    [Fact]
    public void AnUnknownReasonCode_GivesTheGenericKeyAndDoesNotThrow()
    {
        var plan = PlanOfStrokes(1);
        var model = new PlanMarkModel(plan);
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.NotBuildable, new PlanReason("a_reason_of_the_future"));

        model.Show(Success(plan, evaluation));

        Assert.Equal("tools.reason.unknown", Keys(model.Marks[0])[1]);
    }

    [Fact]
    public void WithoutAResult_EveryPartIsCalculating()
    {
        var plan = PlanOfStrokes(2);
        var model = new PlanMarkModel(plan);

        model.Show(null);

        Assert.Equal(2, model.Marks.Count);
        Assert.All(model.Marks, mark => Assert.Equal(PlanMarkClass.Unknown, mark.Class));
        Assert.All(model.Marks, mark => Assert.Equal([MissingStatusKey], Keys(mark)));
    }

    [Fact]
    public void AFailedQuery_SaysSo()
    {
        var plan = PlanOfStrokes(1);
        var model = new PlanMarkModel(plan);

        model.Show(PreviewResult.Failure(PlanId, plan.Version, 0, "failed"));

        Assert.Equal(["tools.status.query_failed"], Keys(model.Marks[0]));
    }

    [Fact]
    public void AResultForAnotherVersionOfThePlan_CountsAsNone()
    {
        var plan = PlanOfStrokes(1);
        var model = new PlanMarkModel(plan);
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.Buildable);
        model.Show(Success(plan, evaluation));

        plan.PlacePoint(50, 50);

        Assert.Equal([MissingStatusKey], Keys(model.Marks[0]));
    }

    [Fact]
    public void AFailureForAnotherVersionOfThePlan_SaysCalculating_NotFailed()
    {
        var plan = PlanOfStrokes(1);
        var model = new PlanMarkModel(plan);
        model.Show(PreviewResult.Failure(PlanId, plan.Version, 0, "failed"));

        plan.PlacePoint(50, 50);

        Assert.Equal([MissingStatusKey], Keys(model.Marks[0]));
    }

    [Fact]
    public void TheModelAndTheAssemblerAgreeOnWhichStrokesAreParts()
    {
        var plan = new ToolPlan(NodeSpacingMm);
        plan.PlacePoint(0, 0);
        plan.FinishStroke();
        plan.PlacePoint(0, 20);
        plan.PlacePoint(10, 20);
        plan.FinishStroke();
        plan.PlacePoint(0, 40);
        var model = new PlanMarkModel(plan);
        model.Show(null);

        var assembled = new RoadPlanAssembler(1000, 1, TestStrokeLimits.Dirt).Assemble([.. PlanConfirmation.StrokesSeen(plan)]);

        Assert.Equal(assembled.Plan.Sections.Length, model.Marks.Count);
    }

    [Fact]
    public void TheSamplesBuildOneEvaluationPartPerPartOfTheModel()
    {
        var plan = new ToolPlan(NodeSpacingMm);
        plan.PlacePoint(0, 0);
        plan.FinishStroke();
        plan.PlacePoint(0, 20);
        plan.PlacePoint(10, 20);
        plan.FinishStroke();
        plan.PlacePoint(0, 40);
        plan.PlacePoint(10, 40);
        var model = new PlanMarkModel(plan);
        model.Show(PlanMarkSamples.Of("mixed", plan));

        Assert.All(model.Marks, mark => Assert.NotEqual(PlanMarkClass.Unknown, mark.Class));
    }

    [Fact]
    public void ReadingAgainWithTheSameResultAndPlan_GivesTheSameList()
    {
        var plan = PlanOfStrokes(1);
        var model = new PlanMarkModel(plan);
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.Buildable);
        model.Show(Success(plan, evaluation));

        var first = model.Marks;

        Assert.Same(first, model.Marks);
    }

    [Fact]
    public void ANewResult_GivesANewList()
    {
        var plan = PlanOfStrokes(1);
        var model = new PlanMarkModel(plan);
        model.Show(null);
        var first = model.Marks;

        model.Show(PreviewResult.Failure(PlanId, plan.Version, 0, "failed"));

        Assert.NotSame(first, model.Marks);
    }

    [Fact]
    public void AStrokeUnderTwoPoints_IsNoPart_AndTheOneBeingDrawnIs()
    {
        var plan = new ToolPlan(NodeSpacingMm);
        plan.PlacePoint(0, 0);
        plan.FinishStroke();
        plan.PlacePoint(0, 20);
        plan.PlacePoint(10, 20);
        var model = new PlanMarkModel(plan);

        model.Show(null);

        Assert.Single(model.Marks);
        Assert.Equal([new Vector2(0, 20), new Vector2(10, 20)], model.Marks[0].Metres);
    }

    [Fact]
    public void APartWithoutAnswer_IsUnknownWithNoText()
    {
        var plan = PlanOfStrokes(2);
        var model = new PlanMarkModel(plan);
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.Buildable);

        model.Show(Success(plan, evaluation));

        Assert.Equal(PlanMarkClass.Unknown, model.Marks[1].Class);
        Assert.Empty(model.Marks[1].Texts);
    }

    // CA-H040-1: each piece of the simulation takes the class of its part, in the order the simulation gives them.
    [Fact]
    public void ThePiecesOfAPart_TakeItsClass()
    {
        var plan = PlanOfMetres([(80, 100), (120, 100)], [(80, 130), (120, 130)]);
        var model = new PlanMarkModel(plan, new PieceRules(), InlinePreviewWorker.Instance);
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.Buildable);
        evaluation.AddPart(PlanPartClass.Adjusted);

        model.Show(Success(plan, evaluation));

        var expected = SimulationPieces(plan).Pieces
            .Select(piece => piece.Section == 0 ? PlanMarkClass.Buildable : PlanMarkClass.Adjusted);
        Assert.Equal(expected, model.Pieces.Pieces.Select(piece => piece.Class));
    }

    // CA-H040-1: a junction takes the gravest class of the parts that reach it.
    [Theory]
    [InlineData(PlanPartClass.Buildable, PlanPartClass.NotBuildable, PlanMarkClass.NotBuildable)]
    [InlineData(PlanPartClass.Adjusted, PlanPartClass.Buildable, PlanMarkClass.Adjusted)]
    public void AJunction_TakesTheGravestClassOfItsParts(PlanPartClass first, PlanPartClass second, PlanMarkClass expected)
    {
        var plan = PlanOfMetres([(80, 100), (120, 100)], [(100, 80), (100, 120)]);
        var model = new PlanMarkModel(plan, new PieceRules(), InlinePreviewWorker.Instance);
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(first);
        evaluation.AddPart(second);

        model.Show(Success(plan, evaluation));

        var simulation = SimulationPieces(plan).Pieces;
        Assert.Equal(simulation.Length, model.Pieces.Pieces.Length);
        var junctions = simulation
            .Select((piece, index) => (piece.Kind, model.Pieces.Pieces[index].Class))
            .Where(piece => piece.Kind == RoadPieceKind.Junction)
            .ToList();
        Assert.Single(junctions);
        Assert.Equal(expected, junctions[0].Class);
    }

    // CA-H040-3: the vertices and the border are those of the simulation, in millimetres of the map.
    [Fact]
    public void ThePieces_KeepTheVerticesAndTheBorderOfTheSimulation()
    {
        var plan = PlanOfMetres([(80, 100), (120, 100)], [(100, 80), (100, 120)]);
        var model = new PlanMarkModel(plan, new PieceRules(), InlinePreviewWorker.Instance);

        model.Show(null);

        var simulation = SimulationPieces(plan);
        Assert.Equal(simulation.Vertices.Select(vertex => new PlanPointMm(vertex.X, vertex.Z)), model.Pieces.Vertices);
        Assert.Equal(simulation.Border.Select(edge => new PlanEdge(edge.From, edge.To)), model.Pieces.Border);
        Assert.Equal(simulation.Pieces.Select(piece => piece.Contour), model.Pieces.Pieces.Select(piece => piece.Contour));
        Assert.All(model.Pieces.Pieces, piece => Assert.Equal(PlanMarkClass.Unknown, piece.Class));
    }

    [Fact]
    public void WithoutRules_ThereAreNoPieces()
    {
        var plan = PlanOfStrokes(1);
        var model = new PlanMarkModel(plan);

        model.Show(null);

        Assert.Empty(model.Pieces.Pieces);
    }

    // CA-H040-4: rebuilt only when the plan or the result changes.
    [Fact]
    public void ReadingThePiecesAgain_GivesTheSameSet_UntilThePlanChanges()
    {
        var plan = PlanOfMetres([(80, 100), (120, 100)]);
        var model = new PlanMarkModel(plan, new PieceRules(), InlinePreviewWorker.Instance);
        model.Show(null);
        var first = model.Pieces;

        Assert.Same(first, model.Pieces);

        plan.PlacePoint(80, 130);
        plan.PlacePoint(120, 130);

        Assert.NotSame(first, model.Pieces);
    }

    // Review M1: the cut runs on the main thread, as the preview runs its evaluator: a failure is a state of the
    // drawing, never an exception every frame. It is cut once per version, and the marks are still drawn.
    [Fact]
    public void AFailingCut_GivesNoPiecesAndItsFailure_OncePerVersion_AndTheMarksStay()
    {
        var plan = PlanOfMetres([(80, 100), (120, 100)]);
        var rules = new FailingPieceRules();
        var model = new PlanMarkModel(plan, rules, InlinePreviewWorker.Instance);
        model.Show(null);

        var thrown = Record.Exception(() => model.Pieces);
        Assert.Null(thrown);
        var calls = rules.Calls;

        Assert.Empty(model.Pieces.Pieces);
        Assert.NotNull(model.PiecesFailure);
        Assert.Single(model.Marks);

        // Showing again marks the model stale, so the read reaches the cutter: the same version is not cut again.
        model.Show(null);
        _ = model.Pieces;
        Assert.Equal(calls, rules.Calls);

        // A new version of the plan is cut again: the failure is not kept for ever.
        plan.PlacePoint(80, 130);
        plan.PlacePoint(120, 130);
        model.Show(null);
        _ = model.Pieces;
        Assert.True(rules.Calls > calls);
    }

    [Fact]
    public void AGoodCut_HasNoFailure()
    {
        var plan = PlanOfMetres([(80, 100), (120, 100)]);
        var model = new PlanMarkModel(plan, new PieceRules(), InlinePreviewWorker.Instance);
        model.Show(null);

        Assert.NotEmpty(model.Pieces.Pieces);
        Assert.Null(model.PiecesFailure);
    }

    // Review m1 (regression of the decision of the card): a branch with no part does not lower the junction, so the
    // roads built of story 046 (section -1) will not make every junction unknown.
    [Fact]
    public void ABranchWithNoPart_DoesNotLowerTheJunction()
    {
        var plan = PlanOfMetres([(80, 100), (120, 100)], [(100, 80), (100, 120)]);
        var model = new PlanMarkModel(plan, new PieceRules(), InlinePreviewWorker.Instance);
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.Adjusted);

        model.Show(Success(plan, evaluation));

        var junction = SimulationPieces(plan).Pieces
            .Select((piece, index) => (piece.Kind, model.Pieces.Pieces[index].Class))
            .Single(piece => piece.Kind == RoadPieceKind.Junction);
        Assert.Equal(PlanMarkClass.Adjusted, junction.Class);
    }

    private static RoadPieces SimulationPieces(ToolPlan plan)
    {
        var assembled = new RoadPlanAssembler(new PieceRules().Types[0].MinWidthMm, 0, TestStrokeLimits.Dirt)
            .Assemble(PlanConfirmation.StrokesSeen(plan));
        return RoadPlanPieces.Of(assembled.Plan, new NoNetwork(), new PieceRules());
    }

    private static ToolPlan PlanOfMetres(params (double X, double Z)[][] strokes)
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

    private static ToolPlan PlanOfStrokes(int strokes)
    {
        var plan = new ToolPlan(NodeSpacingMm);
        for (var stroke = 0; stroke < strokes; stroke++)
        {
            plan.PlacePoint(0, stroke * 20);
            plan.PlacePoint(10, stroke * 20);
            plan.FinishStroke();
        }

        return plan;
    }

    private static PreviewResult Success(ToolPlan plan, PlanEvaluation evaluation) =>
        PreviewResult.Success(PlanId, plan.Version, 0, evaluation);

    private static List<string> Keys(PlanMark mark) => [.. mark.Texts.Select(key => key.Value)];
}
