using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story obras-hidraulicas 015i: the buttons of the intake of a ditch that carries on from another, whose bed
/// it meets while the player does not touch them.</summary>
public class DitchPlanControllerJointTests
{
    private const double Z = 41;
    private const int Row = 20;
    private const int OldDepth = 5_000;
    private const int NewDepth = 3_000;
    private const int Step = 500;

    private readonly DitchHarness _ditch = new();

    public DitchPlanControllerJointTests()
    {
        _ditch.Options.Shallow();
        _ditch.Options.Shallow();
    }

    [Fact]
    public void TheIntake_IsTheOneThatMeetsTheOldBed()
    {
        ContinueTheBuiltDitch();

        Assert.Equal((NewDepth, OldDepth), (_ditch.Options.Depth, _ditch.Options.IntakeDepth));
        Assert.Equal(OldDepth, FirstDepthDug());
    }

    [Fact]
    public void Deeper_GoesDownFromTheOldBed_AndShallowerPutsItBack()
    {
        ContinueTheBuiltDitch();

        _ditch.Options.DeepenIntake();
        _ditch.See();
        Assert.Equal((OldDepth + Step, OldDepth + Step), (_ditch.Options.IntakeDepth, FirstDepthDug()));

        _ditch.Options.ShallowIntake();
        _ditch.See();
        Assert.Equal((OldDepth, OldDepth), (_ditch.Options.IntakeDepth, FirstDepthDug()));
        Assert.Null(_ditch.Plan.CurrentPlanStroke!.Bed!.Value.IntakeDepth);
    }

    // The depth of the ditch is an intake like any other: it does not mean "untouched" here.
    [Fact]
    public void TheDepthOfTheDitch_CanBeChosenAsItsIntake()
    {
        ContinueTheBuiltDitch();

        for (var depth = OldDepth - Step; depth >= NewDepth - Step; depth -= Step)
        {
            _ditch.Options.ShallowIntake();
            _ditch.See();
            Assert.Equal((depth, depth), (_ditch.Options.IntakeDepth, FirstDepthDug()));
        }
    }

    // Two presses before the answer to the first.
    [Fact]
    public void WhileItCalculates_TheButtonsGoOnFromTheSameIntake()
    {
        ContinueTheBuiltDitch();

        _ditch.Options.DeepenIntake();
        _ditch.Options.ShallowIntake();
        Assert.Equal(OldDepth, _ditch.Options.IntakeDepth);
        _ditch.Options.ShallowIntake();
        _ditch.See();

        Assert.Equal((OldDepth - Step, OldDepth - Step), (_ditch.Options.IntakeDepth, FirstDepthDug()));
    }

    [Fact]
    public void WithNoStrokeInProgress_TheIntakeIsTheDepthAgain()
    {
        ContinueTheBuiltDitch();
        Assert.Equal(OldDepth, _ditch.Options.IntakeDepth);

        _ditch.Plan.FinishStroke();

        Assert.Equal(NewDepth, _ditch.Options.IntakeDepth);
    }

    [Fact]
    public void AwayFromAnyDitch_TheIntakeIsTheDepth()
    {
        _ditch.Draw((40, Z), (50, Z));
        _ditch.See();

        Assert.Equal((NewDepth, NewDepth), (_ditch.Options.IntakeDepth, FirstDepthDug()));
    }

    // The joint asks for a cut past the most: the value is shown, and the button that lowers it goes back in range.
    [Fact]
    public void WithAJointPastTheDeepestIntake_OnlyShallowerMoves_ToTheDeepest()
    {
        const int Deepest = 15_000;
        ContinueTheBuiltDitch(oldDepth: Deepest + 2_000);
        Assert.Equal(Deepest + 2_000, _ditch.Options.IntakeDepth);
        Assert.False(_ditch.Options.CanRaise(DitchOption.Intake));

        _ditch.Options.DeepenIntake();
        Assert.Equal(Deepest + 2_000, _ditch.Options.IntakeDepth);

        _ditch.Options.ShallowIntake();
        Assert.Equal(Deepest, _ditch.Options.IntakeDepth);
    }

    // The bed the first face gets, under the flat ground of the harness.
    private int FirstDepthDug() =>
        TerrainHarness.Ground - Assert.Single(_ditch.Controller.Detail!.Traces).Levels[0].Bed.Units;

    // From the east tip of the built one to the east.
    private void ContinueTheBuiltDitch(int oldDepth = OldDepth)
    {
        _ditch.Build(Row, fromColumn: 20, toColumn: 25, oldDepth);
        _ditch.Draw((51, Z), (61, Z));
        _ditch.See();
    }
}
