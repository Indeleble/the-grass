using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 048b: what the panel and the cursor read of the curve mode.</summary>
public class RoadToolInputCurvePanelTests
{
    private const string WaitsKey = "tools.gesture.curve_control_point";
    private const string NoPointKey = "tools.gesture.no_point";
    private static readonly ScreenPoint Anywhere = new(10, 10);
    private static readonly CurveLimits Limits = new(3000, ToleranceMm: 1);

    private readonly ToolPlan _roads = new(2000);
    private readonly ToolPlan _terrain = new(2000);
    private readonly ToolSelector _selector;
    private Vector3? _ground = default(Vector3);
    private readonly RoadToolInput _input;

    public RoadToolInputCurvePanelTests()
    {
        _selector = new ToolSelector(_roads, _terrain, RoadToolInputTests.Profiles());
        _input = new RoadToolInput(_selector, _roads, _ => _ground, curve: Limits);
        _selector.Select(ToolKind.Roads);
    }

    private IPlanModes Modes => Assert.IsAssignableFrom<IPlanModes>(_selector.PlanModes);

    private ToolOptions Options => _selector.Options(ToolKind.Roads);

    // CA-H048-2: the panel only knows the selector.
    [Fact]
    public void TheRoadsInputWithCurvesOffersItsModesToTheSelector()
    {
        Assert.Same(_input, _selector.PlanModes);
    }

    // CA-H048-2
    [Fact]
    public void WithoutCurvesNoModesAreOffered()
    {
        var selector = new ToolSelector(_roads, _terrain, RoadToolInputTests.Profiles());

        _ = new RoadToolInput(selector, _roads, _ => _ground);

        Assert.Null(selector.PlanModes);
    }

    // CA-H048-2
    [Theory]
    [InlineData(PlanMode.Straight, PlanShape.Straight, CurveGesture.Tangent)]
    [InlineData(PlanMode.CurveTangent, PlanShape.Curve, CurveGesture.Tangent)]
    [InlineData(PlanMode.CurveThreePoints, PlanShape.Curve, CurveGesture.ThreePoints)]
    public void ChoosingAModeSetsItAndSaysItIsTheActiveOne(PlanMode mode, PlanShape shape, CurveGesture gesture)
    {
        Assert.True(Modes.Choose(mode));

        Assert.Equal((shape, gesture), (Options.Shape, Options.Gesture));
        Assert.Equal(mode, Modes.Mode);
    }

    // CA-H048-2: the keys and the panel show the same thing.
    [Fact]
    public void TheModeFollowsTheKeys()
    {
        _input.ToggleCurve();
        _input.ToggleThreePoints();

        Assert.Equal(PlanMode.CurveThreePoints, Modes.Mode);
    }

    // CA-H048-2: straight keeps the kind of curve for the key M (CA-H051-1).
    [Fact]
    public void ChoosingStraightRemembersTheKindOfCurve()
    {
        Modes.Choose(PlanMode.CurveThreePoints);
        Modes.Choose(PlanMode.Straight);

        _input.ToggleCurve();

        Assert.Equal(PlanMode.CurveThreePoints, Modes.Mode);
    }

    // CA-H048-2: from straight to three points is one step, not two (rule 6).
    [Fact]
    public void ChoosingWithAPlanIsASingleStepOfUndo()
    {
        ClickAt(0, 0);
        Modes.Choose(PlanMode.CurveThreePoints);

        _roads.Undo();

        Assert.Equal((PlanShape.Straight, CurveGesture.Tangent), (Options.Shape, Options.Gesture));
        Assert.Single(_roads.CurrentStroke);
    }

    // CA-H048-2: clicking the mode already active is no change.
    [Fact]
    public void ChoosingTheActiveModeKeepsTheGestureAndAddsNoStep()
    {
        ArmAt(30, 0);

        Assert.True(Modes.Choose(PlanMode.CurveThreePoints));

        Assert.NotNull(_roads.ArmedControl);
    }

    // CA-H048-2
    [Theory]
    [InlineData(ToolKind.Terrain, 1)]
    [InlineData(ToolKind.Roads, 2)]
    public void OutOfDrawingRoadsThereIsNoModeToShowOrChoose(ToolKind tool, int subTool)
    {
        _selector.Select(tool);
        _selector.SelectSubTool(subTool);

        Assert.Null(Modes.Mode);
        Assert.False(Modes.Choose(PlanMode.CurveTangent));
        Assert.Equal(PlanShape.Straight, Options.Shape);
    }

    // CA-H048-3
    [Fact]
    public void WithTheGestureArmedTheCursorSaysItWaitsForTheEnd()
    {
        Modes.Choose(PlanMode.CurveThreePoints);
        ClickAt(0, 0);
        var before = Modes.CursorHint;

        ClickAt(30, 0);

        Assert.Null(before);
        Assert.Equal(WaitsKey, Modes.CursorHint?.Value);
    }

    // CA-H048-3: nothing is said once the gesture is gone, however it went.
    [Theory]
    [InlineData("complete")]
    [InlineData("cancel")]
    [InlineData("leave")]
    public void WithoutTheGestureTheCursorSaysNothing(string how)
    {
        ArmAt(30, 0);

        switch (how)
        {
            case "complete":
                ClickAt(30, 10);
                break;
            case "cancel":
                _input.TryCancelGesture();
                break;
            default:
                _selector.Select(ToolKind.Terrain);
                break;
        }

        Assert.Null(Modes.CursorHint);
    }

    // CA-H048-7
    [Fact]
    public void AClickWithNoPointUnderTheCursorIsSaidAndKeepsTheGesture()
    {
        ArmAt(30, 0);

        ClickNowhere();

        Assert.Equal(NoPointKey, Modes.CursorHint?.Value);
        Assert.NotNull(_roads.ArmedControl);
        Assert.Single(_roads.CurrentStroke);
    }

    // CA-H048-7: the message is of the click that failed; the next one with ground takes it away.
    [Fact]
    public void AClickOnTheGroundTakesTheMessageAway()
    {
        ArmAt(30, 0);
        ClickNowhere();

        // No curve of three points ends where it starts, so the gesture goes on.
        ClickAt(0, 0);

        Assert.Equal(WaitsKey, Modes.CursorHint?.Value);
    }

    // CA-H048-7: a gesture armed again starts with no message.
    [Fact]
    public void AGestureArmedAgainDoesNotCarryTheMessage()
    {
        ArmAt(30, 0);
        ClickNowhere();
        _input.TryCancelGesture();

        ClickAt(30, 0);

        Assert.Equal(WaitsKey, Modes.CursorHint?.Value);
    }

    // CA-H048-7: with nothing armed there is no gesture to speak of.
    [Fact]
    public void WithoutAGestureAClickNowhereSaysNothing()
    {
        Modes.Choose(PlanMode.CurveThreePoints);
        ClickAt(0, 0);

        ClickNowhere();

        Assert.Null(Modes.CursorHint);
    }

    private void ArmAt(float x, float z)
    {
        Modes.Choose(PlanMode.CurveThreePoints);
        ClickAt(0, 0);
        ClickAt(x, z);
    }

    private void ClickAt(float x, float z)
    {
        _ground = new Vector3(x, 0, z);
        _input.Click(Anywhere, doubleClick: false);
    }

    private void ClickNowhere()
    {
        _ground = null;
        _input.Click(Anywhere, doubleClick: false);
    }
}
