using System.Linq;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 089b1: the level through a plan that comes back, a reopened area and the history.</summary>
public partial class FillOptionsTests
{
    // CA-H089b1-5
    [Fact]
    public void AnAreaThatComesBackToAnEmptyPlan_PutsItsLevelInForce()
    {
        var first = DrawAndSend(groundM: 120);
        DrawAndSend(groundM: 90);

        _plan.Return([first]);
        Assert.Equal(Start, _fill.Level);
        _plan.Undo();
        Assert.Null(_fill.Level);
        _plan.Redo();
        Assert.Equal(Start, _fill.Level);

        _plan.PlacePoint(30, 30);

        Assert.Equal(Start, _plan.CurrentPlanStroke!.Level);
    }

    // CA-H089b1-5: the vertex is taken from under the plan that came back.
    [Fact]
    public void SteppingBackTheOnlyVertexUnderAReturnedArea_PutsTheLevelOfThatArea()
    {
        var first = DrawAndSend(groundM: 120);
        DrawAndSend(groundM: 90);
        _groundM = 70;
        _plan.PlacePoint(0, 0);
        _plan.Return([first]);
        Assert.Equal(70 * Metre, _fill.Level);

        _plan.TryStepBack();
        Assert.Equal(Start, _fill.Level);
        _plan.Redo();
        Assert.Equal(70 * Metre, _fill.Level);
        _plan.Undo();
        Assert.Equal(Start, _fill.Level);
        _plan.PlacePoint(30, 30);

        Assert.Equal(Start, _plan.CurrentPlanStroke!.Level);
    }

    // CA-H089b1-6: a change of level made on a reopened area leaves with it.
    [Fact]
    public void UndoingAChangeOfAReopenedAreaThatWasSteppedBack_LeavesTheLevelInForce()
    {
        const int InForce = Start + (40 * Step);
        LeaveAnAreaUnderAnotherLevelInForce(40);
        _plan.Reopen(_plan.Strokes[0], StrokeEnd.End);
        _fill.Raise();
        _plan.TryStepBack();
        Assert.Equal(InForce, _fill.Level);

        _plan.Undo();
        Assert.Equal(InForce, _fill.Level);
        _plan.Redo();
        Assert.Equal(InForce, _fill.Level);
        _plan.Redo();

        Assert.Equal((Start + Step, Start + Step), (_plan.CurrentPlanStroke!.Level, _fill.Level));
    }

    // CA-H089b1-7
    [Fact]
    public void UndoingAndRedoingAReopening_MovesTheLevelWithIt()
    {
        const int InForce = Start + (40 * Step);
        LeaveAnAreaUnderAnotherLevelInForce(40);

        _plan.Reopen(_plan.Strokes[0], StrokeEnd.End);
        Assert.Equal(Start, _fill.Level);
        _plan.Undo();
        Assert.Equal(InForce, _fill.Level);
        _plan.Redo();

        Assert.Equal(Start, _fill.Level);
    }

    // CA-H089b1-5: with the vertex gone from under them, the level is that of the last area there is.
    [Fact]
    public void UndoingAReturnAfterSteppingBackTheVertexUnderIt_PutsTheLevelOfTheAreaThatStays()
    {
        var first = DrawAndSend(groundM: 120);
        var second = DrawAndSend(groundM: 90);
        _groundM = 70;
        _plan.PlacePoint(0, 0);
        _plan.Return([first]);
        _plan.Return([second]);
        _plan.TryStepBack();
        Assert.Equal(90 * Metre, _fill.Level);

        _plan.Undo();
        Assert.Equal(Start, _fill.Level);
        _plan.Redo();
        Assert.Equal(90 * Metre, _fill.Level);
        _plan.Redo();
        Assert.Equal(70 * Metre, _fill.Level);
        _plan.Undo();
        _plan.Undo();
        _plan.PlacePoint(30, 30);

        Assert.Equal(Start, _plan.CurrentPlanStroke!.Level);
    }

    // CA-H089b1-7: an area dropped for being too small comes back with its own level.
    [Fact]
    public void UndoingADroppedAreaUnderAReturnedOne_GivesItBackItsLevel()
    {
        var returned = DrawAndSend(groundM: 120);
        _groundM = 90;
        _plan.PlacePoint(0, 0);
        _plan.FinishStroke();
        _groundM = 70;
        _plan.PlacePoint(0, 0);
        _plan.Return([returned]);
        _plan.TryStepBack();
        Assert.Equal(Start, _fill.Level);

        _plan.Undo();
        Assert.Null(_fill.Level);
        _plan.Undo();
        Assert.Equal(90 * Metre, _plan.CurrentPlanStroke!.Level);
        _plan.Redo();
        Assert.Null(_fill.Level);
        _plan.Redo();
        Assert.Equal(Start, _fill.Level);
        _plan.Redo();

        Assert.Equal(70 * Metre, _plan.CurrentPlanStroke!.Level);
    }

    // CA-H089b1-5: dropping the area in progress leaves the same as stepping it back.
    [Fact]
    public void DroppingTheAreaInProgressUnderAReturnedOne_PutsTheLevelOfThatArea()
    {
        var returned = DrawAndSend(groundM: 120);
        _groundM = 70;
        _plan.PlacePoint(0, 0);
        _plan.Return([returned]);

        _plan.FinishStroke();
        Assert.Equal(Start, _fill.Level);
        _plan.Undo();
        Assert.Equal(70 * Metre, _plan.CurrentPlanStroke!.Level);
        _plan.Redo();

        Assert.Equal(Start, _fill.Level);
    }

    // CA-H089b1-5: a trench has no level to leave behind.
    [Fact]
    public void SteppingBackATrenchUnderAReturnedArea_PutsTheLevelOfThatArea()
    {
        _active = SubTool.Excavate;
        _plan.PlacePoint(0, 0);
        _plan.Return([Area(120 * Metre)]);
        Assert.Null(_fill.Level);

        _plan.TryStepBack();
        Assert.Equal(Start, _fill.Level);
        _plan.Redo();

        Assert.Null(_fill.Level);
    }

    // CA-H089b1-6: a change of option of the plan is one more step.
    [Fact]
    public void AChangeOfLevelOnTheLastAreaLeft_IsUndoneAndRedone()
    {
        _groundM = 70;
        _plan.PlacePoint(0, 0);
        _plan.Return([Area(Start)]);
        _plan.TryStepBack();

        _fill.Raise();
        Assert.Equal(Start + Step, _fill.Level);
        _plan.Undo();
        Assert.Equal(Start, _fill.Level);
        _plan.Redo();

        Assert.Equal(Start + Step, _fill.Level);
    }

    // CA-H089b1-1
    [Fact]
    public void ACutTrench_KeepsItsSubToolInBothPieces_ThroughUndoAndRedo()
    {
        _active = SubTool.Excavate;
        Draw((0, 0), (10, 0));
        _trench.Widen();

        Draw((20, 0));
        AssertBothPiecesAreTrenches();
        _plan.Undo();
        Assert.Equal(SubTool.Excavate, _plan.CurrentPlanStroke!.SubTool);
        _plan.Redo();

        AssertBothPiecesAreTrenches();
    }

    private void AssertBothPiecesAreTrenches() => Assert.Equal(
        (SubTool.Excavate, SubTool.Excavate),
        (_plan.Strokes.Single().SubTool, _plan.CurrentPlanStroke!.SubTool));

    // Draws an area on that ground and takes it away, as confirming it does.
    private PlanStroke DrawAndSend(double groundM)
    {
        _groundM = groundM;
        Draw(Square);
        _plan.FinishStroke();
        var sent = _plan.Strokes.Single();
        _plan.TryDiscard(confirmed: true);
        return sent;
    }

    // A finished area at the starting level, and the level in force that many steps above it.
    private void LeaveAnAreaUnderAnotherLevelInForce(int steps)
    {
        Draw(Square);
        _plan.FinishStroke();
        _plan.PlacePoint(30, 30);
        Repeat(_fill.Raise, steps);
        _plan.TryStepBack();
    }

    private static PlanStroke Area(int level) =>
        new([new(0, 0), new(10_000, 0), new(10_000, 10_000), new(0, 10_000)]) { SubTool = SubTool.Fill, Level = level };
}
