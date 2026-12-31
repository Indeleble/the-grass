using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.HydraulicWorks;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story obras-hidraulicas 015h: the button of "at one height" of the ditch.</summary>
public class DitchPlanControllerLevelTests
{
    private const double Z = 41;
    private const int Row = 20;
    private const int HalfMetre = TerrainHarness.Metre / 2;

    private readonly DitchHarness _ditch = new();

    [Fact]
    public void OnFlatGround_TheButtonShowsOff_AndPressingItIsOneStepOfTheWholeStroke()
    {
        _ditch.Draw((40, Z), (50, Z), (60, Z));
        _ditch.See();
        Assert.False(_ditch.Controller.IsLevel);

        _ditch.Controller.ToggleLevel();

        Assert.True(_ditch.Controller.IsLevel);
        Assert.Empty(_ditch.Plan.Strokes);
        Assert.Equal(3, _ditch.Plan.CurrentStroke.Count);
        _ditch.Plan.Undo();
        _ditch.See();
        Assert.False(_ditch.Controller.IsLevel);
        Assert.Equal(3, _ditch.Plan.CurrentStroke.Count);
    }

    // The west end opens into a trench and the east end is in higher ground.
    [Fact]
    public void WithOneMouthAtTheLowerEnd_TheButtonShowsOn_AndTakesItOff()
    {
        FieldOverTheRiver();
        Assert.True(_ditch.Controller.IsLevel);

        _ditch.Controller.ToggleLevel();
        _ditch.See();

        Assert.False(_ditch.Controller.IsLevel);
        _ditch.Plan.Undo();
        _ditch.See();
        Assert.True(_ditch.Controller.IsLevel);
    }

    [Fact]
    public void BeforeThePreviewSaysWhatItIs_TheButtonDoesNothing()
    {
        _ditch.Draw((40, Z), (50, Z));
        var version = _ditch.Plan.Version;

        _ditch.Controller.ToggleLevel();

        Assert.Null(_ditch.Controller.IsLevel);
        Assert.Equal(version, _ditch.Plan.Version);
    }

    [Fact]
    public void WithNoStrokeInProgress_ThereIsNoButton()
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        _ditch.See();

        Assert.Null(_ditch.Controller.IsLevel);
    }

    [Fact]
    public void Pressed_TheCommandHasTheBedAtOneHeight_AndTheIntakeAndSlopeComeBackAfter()
    {
        _ditch.Options.ShallowIntake();
        _ditch.Options.Steepen();
        _ditch.Draw((40, Z), (50, Z));
        _ditch.See();
        _ditch.Controller.ToggleLevel();
        _ditch.See();

        Assert.All(
            Assert.Single(_ditch.Controller.Detail!.Traces).Levels,
            level => Assert.Equal(TerrainHarness.Ground - HalfMetre, level.Bed.Units));

        _ditch.Controller.ToggleLevel();
        _ditch.See();
        _ditch.ConfirmAndWait();

        var trace = Assert.Single(Assert.Single(_ditch.Sent).Traces);
        Assert.Equal(new Ratio(1_000, 1_000_000), trace.Slope);
        Assert.Equal(TerrainHarness.Ground - 4_500, Assert.Single(trace.Pins).Bed.Units);
    }

    [Fact]
    public void Pressed_AcrossATrench_GoesForBothDitches()
    {
        _ditch.DigTrench(column: 25);
        _ditch.Draw((40, Z), (64, Z));
        _ditch.See();

        _ditch.Controller.ToggleLevel();
        _ditch.See();
        _ditch.ConfirmAndWait();

        var traces = Assert.Single(_ditch.Sent).Traces;
        Assert.Equal(2, traces.Length);
        Assert.All(traces, trace => Assert.Equal(TerrainHarness.Ground - HalfMetre, Assert.Single(trace.Pins).Bed.Units));
    }

    private void FieldOverTheRiver()
    {
        _ditch.DigTrench(column: 20);
        for (var column = 27; column <= 32; column++)
        {
            _ditch.Ground.Raised.Add((column, Row));
        }

        _ditch.Draw((41, Z), (60, Z));
        _ditch.See();
    }
}
