using System;
using System.Collections.Generic;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story obras-hidraulicas 016e: what the button of "at one height" of the panel shows.</summary>
public class DitchLevelButtonTests
{
    private const double Z = 41;
    private const int Row = 20;

    private static readonly TextKey NeedsStroke = new("tools.disabled.level_needs_stroke");
    private static readonly TextKey Calculating = new("tools.status.calculating");

    private readonly DitchHarness _ditch;
    private readonly DitchToolFeed _feed;
    private readonly DitchSight _sight;
    // Chained over the feed of the ditches: that of the roads is the one that fills the capture.
    private readonly RoadToolFeed _roads;
    private bool _published;

    public DitchLevelButtonTests()
        : this(new DitchHarness())
    {
    }

    private DitchLevelButtonTests(DitchHarness ditch)
    {
        _ditch = ditch;
        _feed = new DitchToolFeed(ditch.Ground.View, ditch.Controller);
        var catalogue = DitchSightTests.Catalogue();
        var quantities = new QuantityFormatter(
            catalogue, DitchSightTests.Languages(), new HashSet<string>(StringComparer.Ordinal) { "m", "%" });
        _sight = new DitchSight(_feed, ditch.Options, TerrainHarness.Shape, catalogue, quantities);
        var terrain = new TerrainToolFeed(_feed, ditch.Ground.Controller);
        var world = new RoadToolWorld(null, _ => throw new NotSupportedException(), TerrainHarness.Shape, 0);
        var roads = new RoadPlanController(new ToolPlan(1_000), ditch.Ground.Capture, ditch.Ground.Orders, world);
        _roads = new RoadToolFeed(terrain, ditch.Ground.Capture, roads);
        _roads.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
    }

    private DitchLevelButton Button => _sight.LevelButton();

    [Fact]
    public void ATraceFromTheRiverToAField_UntouchedButton_ShowsOn()
    {
        FieldOverTheRiver();

        Assert.Equal((true, true), (Button.IsOn, Button.IsEnabled));
        Assert.Null(Button.DisabledReason);
        Assert.Equal("tools.ditch_option.level", Button.Name.Value);
    }

    [Fact]
    public void Pressed_ItChanges_AndUndoGivesItBack()
    {
        FieldOverTheRiver();
        var version = _sight.OptionsVersion;

        _sight.PressLevel();
        See();

        Assert.False(Button.IsOn);
        Assert.NotEqual(version, _sight.OptionsVersion);
        _ditch.Plan.Undo();
        See();
        Assert.True(Button.IsOn);
    }

    [Fact]
    public void WithNothingDrawn_ItIsOffAndDisabled_AndSaysWhy()
    {
        See();

        Assert.Equal(new DitchLevelButton(Button.Name, false, false, NeedsStroke), Button);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void WithNoStrokeInProgress_ItShowsTheLastOne_Disabled(int points)
    {
        FieldOverTheRiver();
        _ditch.Plan.FinishStroke();
        if (points == 1)
        {
            _ditch.Draw((40, 20));
        }

        See();

        if (points == 2)
        {
            Assert.Equal((true, false, NeedsStroke), (Button.IsOn, Button.IsEnabled, Button.DisabledReason));
        }
        else
        {
            Assert.Equal((true, false), (Button.IsOn, Button.IsEnabled));
        }
    }

    [Fact]
    public void Disabled_PressingItDoesNothing()
    {
        FieldOverTheRiver();
        _ditch.Plan.FinishStroke();
        See();
        var version = _ditch.Plan.Version;

        _sight.PressLevel();

        Assert.Equal(version, _ditch.Plan.Version);
    }

    [Fact]
    public void WhileTheFirstAnswerIsNotHere_ItIsDisabledByTheCalculation()
    {
        _ditch.Draw((40, Z), (50, Z));

        Assert.Equal((false, false, Calculating), (Button.IsOn, Button.IsEnabled, Button.DisabledReason));
    }

    [Fact]
    public void WhileANewAnswerIsCalculated_ItKeepsWhatItShowed()
    {
        FieldOverTheRiver();
        Assert.True(Button.IsOn);

        _ditch.Draw((64, Z));

        Assert.Null(_ditch.Controller.Detail);
        Assert.Equal((true, true), (Button.IsOn, Button.IsEnabled));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void IntakeAndSlopeRows_StayAndTouchingThemTakesItOff(bool intake)
    {
        FieldOverTheRiver();
        _sight.PressLevel();
        _sight.PressLevel();
        See();
        Assert.True(Button.IsOn);

        if (intake)
        {
            _ditch.Options.DeepenIntake();
        }
        else
        {
            _ditch.Options.Steepen();
        }

        See();

        Assert.False(Button.IsOn);
        Assert.Equal(4, _sight.OptionRows().Count);
    }

    // The western ditch opens into the trench at its lower end; the eastern one starts past it, on flat ground.
    [Fact]
    public void AStrokePartedInALevelDitchAndAnother_ShowsOff()
    {
        _ditch.DigTrench(column: 20);
        for (var column = 14; column <= 16; column++)
        {
            _ditch.Ground.Raised.Add((column, Row));
        }

        _ditch.Draw((30, Z), (60, Z));
        See();

        Assert.Equal(2, _ditch.Controller.Detail!.Traces.Length);
        Assert.Equal((false, true), (Button.IsOn, Button.IsEnabled));
    }

    private void FieldOverTheRiver()
    {
        _ditch.DigTrench(column: 20);
        for (var column = 27; column <= 32; column++)
        {
            _ditch.Ground.Raised.Add((column, Row));
        }

        _ditch.Draw((41, Z), (60, Z));
        See();
    }

    // As some frames of the game do, through the feed.
    private void See()
    {
        _feed.Frame(ToolKind.Ditches);
        // The first snapshot is taken after the test has dug and raised its ground.
        if (!_published)
        {
            _ditch.Ground.PublishFull();
            _published = true;
        }

        _ditch.Ground.PublishStep();
        TakeAll();
        _feed.Frame(ToolKind.Ditches);
        _feed.Frame(ToolKind.Ditches);
    }

    private void TakeAll()
    {
        while (_roads.TryTakeNext(out var publication))
        {
            _roads.Release(publication);
        }
    }
}
