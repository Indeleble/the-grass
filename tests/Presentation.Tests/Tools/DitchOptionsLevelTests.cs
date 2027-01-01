using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story obras-hidraulicas 015h: what the player chose with the button is of one stroke.</summary>
public class DitchOptionsLevelTests
{
    private readonly ToolPlan _plan = new(minPointSpacingMm: 1_000);
    private readonly DitchOptions _ditch;

    public DitchOptionsLevelTests() => _ditch = new DitchOptions(
        _plan,
        DitchPlanController.LimitsOf(DitchHarness.Types.Get(0)),
        new DitchSteps(0.1, 0.1, 0.05, 0.001, 0.05));

    private bool? Choice => _plan.CurrentPlanStroke!.Bed!.Value.LevelChoice;

    [Fact]
    public void SetLevel_GoesForTheStrokeInProgress_InOneStepWithoutCuttingIt()
    {
        Draw(0, 10, 20);

        _ditch.SetLevel(true);

        Assert.True(Choice);
        Assert.Empty(_plan.Strokes);
        _plan.Undo();
        Assert.Null(Choice);
        Assert.Equal(3, _plan.CurrentStroke.Count);
        _plan.Redo();
        Assert.True(Choice);
    }

    [Fact]
    public void SetLevel_WithNoStroke_DoesNothing()
    {
        var version = _plan.Version;

        _ditch.SetLevel(true);

        Assert.Equal(version, _plan.Version);
        Draw(0, 10);
        Assert.Null(Choice);
    }

    [Theory]
    [InlineData(nameof(DitchOptions.DeepenIntake))]
    [InlineData(nameof(DitchOptions.ShallowIntake))]
    [InlineData(nameof(DitchOptions.Steepen))]
    public void TouchingTheIntakeOrTheSlope_TakesItOff(string button)
    {
        Draw(0, 10);
        _ditch.SetLevel(true);

        typeof(DitchOptions).GetMethod(button)!.Invoke(_ditch, null);

        Assert.False(Choice);
    }

    [Fact]
    public void TheNextStroke_IsLeftToItsEndsAgain_AndTheFinishedOneKeepsItsChoice()
    {
        Draw(0, 10);
        _ditch.SetLevel(true);
        _plan.FinishStroke();

        Draw(20, 30);

        Assert.Null(Choice);
        Assert.True(Assert.Single(_plan.Strokes).Bed!.Value.LevelChoice);
    }

    [Fact]
    public void TheDitchACutStarts_IsLeftToItsEnds()
    {
        Draw(0, 10);
        _ditch.SetLevel(true);
        _ditch.Widen();

        Draw(20);

        Assert.Null(Choice);
        Assert.True(Assert.Single(_plan.Strokes).Bed!.Value.LevelChoice);
        _plan.Undo();
        Assert.True(Choice);
    }

    [Fact]
    public void AStrokeSteppedBackToNothing_DoesNotPassItsChoiceToAnother()
    {
        Draw(0, 10);
        _plan.FinishStroke();
        Draw(20, 30);
        _ditch.SetLevel(true);
        Assert.True(_plan.TryStepBack());
        Assert.True(_plan.TryStepBack());

        Draw(40, 50);

        Assert.Null(Choice);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AStrokeSteppedBackAndRedone_HasItsChoiceAgain(bool isSecond)
    {
        if (isSecond)
        {
            Draw(0, 10);
            _plan.FinishStroke();
        }

        Draw(20, 30);
        _ditch.SetLevel(true);
        _plan.TryStepBack();
        _plan.TryStepBack();

        _plan.Redo();
        _plan.Redo();

        Assert.True(Choice);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AChangeUndoneBeforeSteppingBack_IsRedoneToo(bool isSecond)
    {
        if (isSecond)
        {
            Draw(0, 10);
            _plan.FinishStroke();
        }

        Draw(20, 30);
        _ditch.SetLevel(true);
        _ditch.DeepenIntake();
        var intake = _ditch.IntakeDepth;
        _plan.Undo();
        _plan.TryStepBack();
        _plan.TryStepBack();

        _plan.Redo();
        _plan.Redo();
        Assert.True(Choice);
        _plan.Redo();

        Assert.False(Choice);
        Assert.Equal(intake, _ditch.IntakeDepth);
    }

    [Fact]
    public void AReopenedStroke_HasItsChoice()
    {
        Draw(0, 10);
        _ditch.SetLevel(false);
        _plan.FinishStroke();
        Draw(20, 30);
        _plan.FinishStroke();

        _plan.Reopen(_plan.Strokes[0], StrokeEnd.End);

        Assert.False(Choice);
        Assert.Equal(new Ratio(0, 1), _ditch.Slope);
    }

    private void Draw(params int[] xMetres)
    {
        foreach (var x in xMetres)
        {
            Assert.Null(_plan.PlacePoint(x, 0));
        }
    }
}
