using System.Linq;
using System.Reflection;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Preview;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story obras-hidraulicas 015: the controller of the ditch tool.</summary>
public class DitchPlanControllerTests
{
    // Along the middle of the row of cells 20, which the harness publishes flat.
    private const double Z = 41;

    private readonly DitchHarness _ditch = new();

    [Fact]
    public void Frame_WithTwoPoints_ShowsTheEvaluationOfTheTrace()
    {
        _ditch.Draw((40, Z), (50, Z));

        _ditch.See();

        Assert.Null(_ditch.Controller.View?.Error);
        Assert.NotNull(_ditch.Controller.View);
        Assert.Empty(Assert.Single(_ditch.Controller.Detail!.Traces).Findings);
        Assert.Equal(PlanPartClass.Buildable, Assert.Single(_ditch.Controller.Detail!.Traces).Class);
        Assert.Equal(PlanPartClass.Buildable, Assert.Single(_ditch.Controller.View.Evaluation!.Parts).Class);
    }

    [Fact]
    public void Frame_AsksNothing_UntilTheDeclaredRegionArrives()
    {
        _ditch.Publish();
        _ditch.Controller.PublicationApplied([]);
        _ditch.Draw((40, Z), (50, Z));
        Assert.NotEmpty(_ditch.Controller.DeclareRegion());

        _ditch.Controller.Frame();

        Assert.Null(_ditch.Controller.View);
        _ditch.Publish();
        _ditch.Controller.Frame();
        Assert.NotNull(_ditch.Controller.View);
    }

    [Fact]
    public void Frame_AsksOnce_PerVersionOfThePlanAndChangeOfWhatIsPublished()
    {
        _ditch.Draw((40, Z), (50, Z));
        _ditch.See();
        var first = _ditch.Controller.View;

        _ditch.Controller.Frame();
        Assert.Same(first, _ditch.Controller.View);

        _ditch.Publish();
        _ditch.Controller.Frame();
        Assert.NotSame(first, _ditch.Controller.View);

        _ditch.Draw((60, Z));
        _ditch.Controller.Frame();
        Assert.Equal(_ditch.Plan.Version, _ditch.Controller.View!.Version);
    }

    [Fact]
    public void AnAnswerOfAnotherVersion_IsNotShown()
    {
        var ditch = new DitchHarness(holdTheView: true);
        ditch.Draw((40, Z), (50, Z));
        ditch.See();
        ditch.Draw((60, Z));

        ditch.Held!.Finish();
        ditch.Controller.Frame();

        Assert.Null(ditch.Controller.View);
        Assert.Null(ditch.Controller.Detail);
    }

    [Fact]
    public void LinesAndArcs_ReachTheEvaluatorAsDrawn_InMillimetres()
    {
        _ditch.Draw((40.0004, Z), (50, Z));
        Assert.Null(_ditch.Plan.PlaceArc(60, Z, new PlanSpan(new Primitive(500))));

        _ditch.See();

        var stroke = Assert.Single(_ditch.Controller.Detail!.Traces).Stroke;
        Assert.Equal(_ditch.Plan.CurrentStroke, stroke.Points.ToArray().Select(point => point.Position));
        Assert.Equal([default, new Primitive(500)], stroke.Primitives.ToArray());
    }

    [Fact]
    public void Confirm_SendsOneCommandForThePlan_FromTheHighSideOfEachDitch()
    {
        // The west end of the first stroke is in lower ground.
        _ditch.Ground.Hollow.Add((25, 20));
        _ditch.DrawStroke((50, Z), (60, Z));
        _ditch.Draw((40, Z + 4), (48, Z + 4));
        _ditch.See();

        _ditch.ConfirmAndWait();

        var command = Assert.Single(_ditch.Sent);
        Assert.Equal(
            [(60_000, 50_000), (40_000, 48_000)],
            command.Traces.Select(trace => (trace.Points[0].Position.X, trace.Points[^1].Position.X)));
        Assert.Equal(ConfirmationResult.Sent, _ditch.Controller.Outcome!.Result);
        Assert.Equal(PlanState.Empty, _ditch.Plan.State);
        Assert.Equal(2, Assert.Single(_ditch.Controller.Queued).Count);
        Assert.Equal(1, _ditch.Controller.QueuedVersion);
    }

    [Fact]
    public void TheCommand_CarriesTheSizeIntakeAndSlopeOfEachStroke()
    {
        _ditch.Options.Widen();
        _ditch.Options.ShallowIntake();
        _ditch.Options.Steepen();
        _ditch.DrawStroke((40, Z), (50, Z));
        _ditch.See();

        _ditch.ConfirmAndWait();

        var trace = Assert.Single(Assert.Single(_ditch.Sent).Traces);
        Assert.Equal(new DitchProfile(60, 5_000, false, false), trace.Profile);
        Assert.Equal(new Ratio(1_000, 1_000_000), trace.Slope);
        Assert.Equal(TerrainHarness.Ground - 4_500, Assert.Single(trace.Pins).Bed.Units);
    }

    // The second stroke runs over the faces of the first one.
    [Fact]
    public void Confirm_WithAPartThatCannotBeBuilt_SendsNothingAndPointsAtTheStrokeDrawn()
    {
        _ditch.DigTrench(column: 25);
        _ditch.DrawStroke((40, Z), (60, Z));
        _ditch.DrawStroke((54, Z), (58, Z));
        _ditch.See();

        _ditch.ConfirmAndWait();

        Assert.Empty(_ditch.Sent);
        var outcome = _ditch.Controller.Outcome!;
        Assert.Equal(
            (ConfirmationResult.Problems, 1, (int?)1, (Mm2?)new Mm2(54_000, 41_000)),
            (outcome.Result, outcome.ProblemCount, outcome.PartIndex, outcome.Position));
    }

    [Fact]
    public void Confirm_WithoutAPreview_SendsNothingAndSaysSo()
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        _ditch.Controller.DeclareRegion();
        _ditch.Publish();

        _ditch.ConfirmAndWait();

        Assert.Empty(_ditch.Sent);
        Assert.Equal(ConfirmationResult.NotSeen, _ditch.Controller.Outcome!.Result);
        Assert.True(_ditch.Plan.HasContent);
    }

    // The ground two metres down at the start leaves the rest too high over the bed.
    [Fact]
    public void Confirm_IfTheRevalidationGivesAnotherClass_SendsNothing()
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        _ditch.See();
        _ditch.Ground.Hollow.UnionWith([(20, 20), (21, 20)]);
        _ditch.Publish();

        _ditch.ConfirmAndWait();

        Assert.Empty(_ditch.Sent);
        Assert.Equal(
            (ConfirmationResult.Differs, (int?)0),
            (_ditch.Controller.Outcome!.Result, _ditch.Controller.Outcome.PartIndex));
    }

    // [PREGUNTA: applied the recommended option] The same class and reasons over a shorter chain is not sent.
    [Fact]
    public void Confirm_IfTheFacesChanged_SendsNothing()
    {
        _ditch.DigTrench(column: 29);
        _ditch.DrawStroke((40, Z), (60, Z));
        _ditch.See();
        var seen = Assert.Single(_ditch.Controller.Detail!.Traces);
        _ditch.DigTrench(column: 28);
        _ditch.Publish();

        _ditch.ConfirmAndWait();

        Assert.Equal(PlanPartClass.Buildable, seen.Class);
        Assert.Empty(_ditch.Sent);
        Assert.Equal(ConfirmationResult.Differs, _ditch.Controller.Outcome!.Result);
    }

    // CA-39l: a publication that changes nothing the ditch reads, as one of water, does not count.
    [Fact]
    public void Confirm_AfterAPublicationWithTheSameGround_Sends()
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        _ditch.See();
        _ditch.Publish();

        _ditch.ConfirmAndWait();

        Assert.Single(_ditch.Sent);
    }

    // Rule 5 of the base: a plan that changes nothing is one problem, of the whole plan.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Confirm_WithOnlyStrokesInsideAHole_SendsNothingAndSaysThatNothingChanges(bool isFinished)
    {
        _ditch.DigTrench(column: 25);
        _ditch.Draw((50.5, 39), (50.5, 43));
        if (isFinished)
        {
            _ditch.Plan.FinishStroke();
        }

        _ditch.See();
        var part = Assert.Single(_ditch.Controller.View!.Evaluation!.Parts);
        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Equal("plan_changes_nothing", Assert.Single(part.Reasons).Code);

        _ditch.ConfirmAndWait();

        Assert.Empty(_ditch.Sent);
        Assert.Single(_ditch.Plan.Strokes);
        var outcome = _ditch.Controller.Outcome!;
        Assert.Equal(
            (ConfirmationResult.Problems, 1, (int?)0, (Mm2?)new Mm2(50_500, 39_000)),
            (outcome.Result, outcome.ProblemCount, outcome.PartIndex, outcome.Position));
    }

    [Fact]
    public void AStrokeInsideAHole_NextToOneThatDigs_IsNoProblem()
    {
        _ditch.DigTrench(column: 25);
        _ditch.DrawStroke((50.5, 39), (50.5, 43));
        _ditch.DrawStroke((40, Z), (48, Z));
        _ditch.See();
        Assert.Equal(PlanPartClass.Buildable, Assert.Single(_ditch.Controller.View!.Evaluation!.Parts).Class);

        _ditch.ConfirmAndWait();

        Assert.Single(Assert.Single(_ditch.Sent).Traces);
    }

    [Fact]
    public void Confirm_IfTheWholePlanIsInAHoleByThen_SendsNothingAndSaysWhatChanged()
    {
        _ditch.DrawStroke((50.5, 39), (50.5, 43));
        _ditch.See();
        Assert.Single(_ditch.Controller.Detail!.Traces);
        _ditch.DigTrench(column: 25);
        _ditch.Publish();

        _ditch.ConfirmAndWait();

        Assert.Empty(_ditch.Sent);
        Assert.Equal(
            (ConfirmationResult.Differs, (int?)0),
            (_ditch.Controller.Outcome!.Result, _ditch.Controller.Outcome.PartIndex));
    }

    // CE-21
    [Theory]
    [InlineData(40.2, 41, false)]
    [InlineData(40.2, 40.2, true)]
    public void FinishStroke_WithBothPointsInTheSameCell_DropsIt(double x, double z, bool isOnePoint)
    {
        _ditch.Draw((x, z));
        if (!isOnePoint)
        {
            _ditch.Draw((x + 1.6, z));
        }

        _ditch.See();
        Assert.Null(_ditch.Controller.View);

        _ditch.Plan.FinishStroke();

        Assert.Empty(_ditch.Plan.Strokes);
    }

    // CE-21: a point on a line between cells is of the cell the stroke leaves or reaches it by, whichever way it goes.
    [Theory]
    [InlineData(40, 41, 38.5, 41)]
    [InlineData(40, 41, 41.5, 41)]
    [InlineData(41, 40, 41, 38.5)]
    [InlineData(41, 40, 41, 41.5)]
    [InlineData(40, 40, 38.5, 38.5)]
    [InlineData(40.5, 41, 42, 41)]
    [InlineData(41.5, 41, 40, 41)]
    [InlineData(41, 40.5, 41, 42)]
    [InlineData(41, 41.5, 41, 40)]
    public void FinishStroke_FromOrToTheEdgeOfItsCell_DropsIt(double x, double z, double endX, double endZ)
    {
        _ditch.Draw((x, z), (endX, endZ));
        _ditch.See();
        Assert.Null(_ditch.Controller.View);

        _ditch.Plan.FinishStroke();

        Assert.Empty(_ditch.Plan.Strokes);
    }

    [Theory]
    [InlineData(40, 41, 37.9, 41)]
    [InlineData(40.5, 41, 42.1, 41)]
    [InlineData(41, 40, 41, 37.9)]
    [InlineData(41, 40.5, 41, 42.1)]
    public void FinishStroke_JustPastTheEdge_KeepsAStrokeThatCanBeDug(double x, double z, double endX, double endZ)
    {
        _ditch.DrawStroke((x, z), (endX, endZ));
        _ditch.See();

        Assert.Single(_ditch.Plan.Strokes);
        Assert.Equal(PlanPartClass.Buildable, Assert.Single(_ditch.Controller.Detail!.Traces).Class);
    }

    // The way back takes away the only face it crossed.
    [Fact]
    public void FinishStroke_ThatGoesToTheNextCellAndBack_DropsIt()
    {
        _ditch.DrawStroke((41, Z), (43, Z), (41, Z));

        Assert.Empty(_ditch.Plan.Strokes);
    }

    // Story 015f: with no face yet there is nothing to cut, so the new size goes for the whole stroke, as with one point.
    [Fact]
    public void ANewSizeOnAStrokeWithoutFaces_SendsOneDitchWithTheIntakeChosen()
    {
        _ditch.Draw((40.2, Z), (41.8, Z));
        _ditch.Options.ShallowIntake();
        _ditch.Options.Widen();
        _ditch.Draw((50, Z));
        _ditch.See();

        _ditch.ConfirmAndWait();

        var trace = Assert.Single(Assert.Single(_ditch.Sent).Traces);
        Assert.Equal((60, 40_200), (trace.Profile.WidthCm, trace.Points[0].Position.X));
        Assert.Equal(TerrainHarness.Ground - 4_500, Assert.Single(trace.Pins).Bed.Units);
    }

    // The cut leaves a second piece without faces; changing the size again does not leave it in the plan.
    [Fact]
    public void ASecondNewSize_WithThePieceOfTheCutStillWithoutFaces_LeavesNoGap()
    {
        _ditch.Draw((40.2, Z), (48.2, Z));
        _ditch.Options.Widen();
        _ditch.Draw((49.8, Z));
        _ditch.Options.Widen();
        _ditch.Draw((58, Z));
        _ditch.See();

        _ditch.ConfirmAndWait();

        Assert.Equal(
            [(50, 40_200, 48_200), (70, 48_200, 58_000)],
            Assert.Single(_ditch.Sent).Traces.Select(trace =>
                (trace.Profile.WidthCm, trace.Points[0].Position.X, trace.Points[^1].Position.X)));
    }

    [Fact]
    public void AStrokeAcrossATrench_IsTwoDitches_OfOneStrokeToUndoAndToSend()
    {
        _ditch.DigTrench(column: 25);
        _ditch.DrawStroke((40, Z), (60, Z));
        _ditch.See();
        Assert.Equal(2, _ditch.Controller.Detail!.Traces.Length);

        _ditch.Plan.Undo();
        _ditch.Plan.Undo();
        _ditch.Plan.Undo();
        _ditch.Controller.Frame();
        Assert.Null(_ditch.Controller.View);

        _ditch.Plan.Redo();
        _ditch.Plan.Redo();
        _ditch.Plan.Redo();
        _ditch.See();
        _ditch.ConfirmAndWait();

        Assert.Equal(2, Assert.Single(_ditch.Sent).Traces.Length);
    }

    [Fact]
    public void Discard_EmptiesTheDitchPlan_AndConfirmingThenSendsNothing()
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        _ditch.See();

        Assert.True(_ditch.Plan.TryDiscard(confirmed: true));
        _ditch.ConfirmAndWait();

        Assert.Empty(_ditch.Sent);
        Assert.Null(_ditch.Controller.View);
    }

    [Fact]
    public void UndoWhileRevalidating_SendsNothing()
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        _ditch.See();

        _ditch.Controller.Confirm();
        _ditch.Controller.Confirm();
        _ditch.Plan.Undo();
        _ditch.Controller.Frame();

        Assert.Empty(_ditch.Sent);
    }

    [Fact]
    public void UndoneAndRedone_SendsWhatIsRedone_AndOnlyOnce()
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        _ditch.DrawStroke((40, Z + 4), (50, Z + 4));
        _ditch.Plan.Undo();
        _ditch.See();
        _ditch.Plan.Redo();
        _ditch.See();

        _ditch.ConfirmAndWait();
        _ditch.Plan.Undo();
        _ditch.Plan.Redo();
        _ditch.See();
        _ditch.ConfirmAndWait();

        Assert.Equal(2, Assert.Single(_ditch.Sent).Traces.Length);
    }

    [Fact]
    public void ACutStroke_SendsEachPieceWithItsSize_AndUndoneTheClickOnlyTheFirst()
    {
        _ditch.Draw((40, Z), (50, Z));
        _ditch.Options.Widen();
        _ditch.Draw((60, Z));
        _ditch.See();
        _ditch.ConfirmAndWait();

        Assert.Equal([50, 60], Assert.Single(_ditch.Sent).Traces.Select(trace => trace.Profile.WidthCm));

        var other = new DitchHarness();
        other.Draw((40, Z), (50, Z));
        other.Options.Widen();
        other.Draw((60, Z));
        other.Plan.Undo();
        other.See();
        other.ConfirmAndWait();

        var trace = Assert.Single(Assert.Single(other.Sent).Traces);
        Assert.Equal((50, 50_000), (trace.Profile.WidthCm, trace.Points[^1].Position.X));
    }

    // Reopening from the start reverses the stroke (tools rule 11), which says nothing to the ditch.
    [Theory]
    [InlineData(StrokeEnd.End, 40_000, 60_000)]
    [InlineData(StrokeEnd.Start, 30_000, 50_000)]
    public void AReopenedStroke_IsSentAsItIsSeen(StrokeEnd end, int first, int last)
    {
        _ditch.Options.ShallowIntake();
        _ditch.DrawStroke((40, Z), (50, Z));
        _ditch.Plan.Reopen(_ditch.Plan.Strokes[0], end);
        _ditch.Draw((end == StrokeEnd.End ? 60 : 30, Z));
        _ditch.See();

        _ditch.ConfirmAndWait();

        var trace = Assert.Single(Assert.Single(_ditch.Sent).Traces);
        Assert.Equal((first, last), (trace.Points[0].Position.X, trace.Points[^1].Position.X));
        Assert.Single(trace.Pins);
    }

    [Theory]
    [InlineData(StrokeEnd.Start)]
    [InlineData(StrokeEnd.End)]
    public void AStrokeReopenedAndFinishedAsItWas_IsTheSameDitch(StrokeEnd end)
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        _ditch.Plan.Reopen(_ditch.Plan.Strokes[0], end);
        _ditch.Plan.FinishStroke();
        _ditch.See();

        _ditch.ConfirmAndWait();

        var trace = Assert.Single(Assert.Single(_ditch.Sent).Traces);
        Assert.Equal((40_000, 50_000), (trace.Points[0].Position.X, trace.Points[^1].Position.X));
    }

    [Fact]
    public void ARejectedOrder_ComesBackWholeInOneStep_PointingAtTheStrokeOfTheDitchAtFault()
    {
        _ditch.DigTrench(column: 25);
        _ditch.DrawStroke((40, Z), (60, Z));
        _ditch.DrawStroke((40, Z + 4), (48, Z + 4));
        _ditch.See();
        _ditch.ConfirmAndWait();
        Assert.Equal(3, Assert.Single(_ditch.Sent).Traces.Length);

        _ditch.Reject(DitchReasons.CodeOf(DitchReasons.TooDeep, trace: 2));

        var outcome = _ditch.Controller.Outcome!;
        Assert.Equal(
            (ConfirmationResult.Returned, (int?)1, (Mm2?)new Mm2(40_000, 45_000)),
            (outcome.Result, outcome.PartIndex, outcome.Position));
        Assert.Equal(DitchReasons.CodeOf(DitchReasons.TooDeep, trace: 2), outcome.Reason);
        Assert.Equal(2, _ditch.Plan.Strokes.Count);
        Assert.Empty(_ditch.Controller.Queued);

        _ditch.Plan.Undo();
        Assert.Empty(_ditch.Plan.Strokes);
        _ditch.Plan.Redo();
        _ditch.See();
        _ditch.ConfirmAndWait();
        Assert.Equal(3, _ditch.Sent[1].Traces.Length);
    }

    [Fact]
    public void AReturnedPlan_JoinsTheStrokeInProgress_AndBothAreSent()
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        _ditch.See();
        _ditch.ConfirmAndWait();
        _ditch.Draw((40, Z + 4), (50, Z + 4));

        _ditch.Reject(new ReasonCode(0));
        _ditch.See();
        _ditch.ConfirmAndWait();

        Assert.Equal(2, _ditch.Sent[1].Traces.Length);
    }

    // A common reason, or one of a mod, names no ditch.
    [Fact]
    public void ARejection_ForAReasonNotOfTheDitches_PointsAtNoStroke()
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        _ditch.See();
        _ditch.ConfirmAndWait();

        _ditch.Reject(new ReasonCode(900));

        Assert.Equal(
            (ConfirmationResult.Returned, (int?)null),
            (_ditch.Controller.Outcome!.Result, _ditch.Controller.Outcome.PartIndex));
        Assert.Single(_ditch.Plan.Strokes);
    }

    [Fact]
    public void EveryDitchReason_HasTheKeyOfItsText()
    {
        var codes = typeof(DitchReasons).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .ToArray();

        Assert.Equal(19, codes.Length);
        Assert.All(codes, code =>
        {
            Assert.Equal($"tools.ditch_reason.{code}", DitchRejectionTexts.Of(code).Value);
            Assert.Equal(DitchRejectionTexts.Of(code), DitchRejectionTexts.Of(DitchReasons.CodeOf(code, trace: 3)));
        });
    }

    [Fact]
    public void ThePlanThatChangesNothing_HasItsOwnText() =>
        Assert.Equal(
            "tools.ditch_reason.plan_changes_nothing", DitchRejectionTexts.Of("plan_changes_nothing").Value);

    [Fact]
    public void AReasonNobodyKnows_HasTheGeneralText()
    {
        Assert.Equal("tools.reason.unknown", DitchRejectionTexts.Of("mod_reason").Value);
        Assert.Equal("tools.reason.unknown", DitchRejectionTexts.Of(new ReasonCode(900)).Value);
    }

    [Fact]
    public void TheLimits_AreThoseOfTheType() =>
        Assert.Equal(
            new DitchLimits(0.2, 1, 0.5, 0.2, 1, 0.5, 0.05, 1.5, new Ratio(0, 1)),
            DitchPlanController.LimitsOf(DitchHarness.Types.Get(0)));
}
