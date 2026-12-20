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
