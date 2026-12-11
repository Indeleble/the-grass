using System;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tests.Time;
using Xunit;

namespace TheGrass.Presentation.Tests.Input;

// Clicks, drags and double clicks from pointer events (camera and controls, rule 15).
public class GestureRecognizerTests
{
    private static readonly GestureSettings Settings = new(DragThresholdPx: 4, DoubleClickIntervalS: 0.3f);
    private static readonly ScreenPoint Origin = new(10, 10);

    private readonly ManualTime _time = new();
    private readonly FakeContext _context = new();
    private readonly GestureRecognizer _recognizer;

    public GestureRecognizerTests() => _recognizer = new GestureRecognizer(Settings, _time, _context);

    [Fact]
    public void Release_AfterMovingLessThanTheThreshold_IsAClick()
    {
        _recognizer.Press(PointerButton.Right, Origin, KeyModifiers.None);

        Assert.Equal(GestureKind.None, _recognizer.Move(new(13, 10)).Kind);
        var released = _recognizer.Release(PointerButton.Right, new(13, 10));

        Assert.Equal(GestureKind.Click, released.Kind);
        Assert.Equal(PointerButton.Right, released.Button);
        Assert.Equal(Origin, released.Origin);
    }

    [Fact]
    public void Move_ByTheThreshold_StartsADragAndThereIsNoClick()
    {
        _recognizer.Press(PointerButton.Right, Origin, KeyModifiers.None);

        var started = _recognizer.Move(new(14, 10));
        var released = _recognizer.Release(PointerButton.Right, new(14, 10));

        Assert.Equal(GestureKind.DragStart, started.Kind);
        Assert.Equal(Origin, started.Origin);
        Assert.Equal(GestureKind.DragEnd, released.Kind);
    }

    [Fact]
    public void Move_AfterTheDragStarted_ReportsEachMoveFromTheOrigin()
    {
        _recognizer.Press(PointerButton.Middle, Origin, KeyModifiers.Shift);
        _recognizer.Move(new(20, 10));

        var moved = _recognizer.Move(new(30, 12));

        Assert.Equal(GestureKind.DragMove, moved.Kind);
        Assert.Equal(Origin, moved.Origin);
        Assert.Equal(new ScreenPoint(30, 12), moved.Position);
        Assert.Equal(KeyModifiers.Shift, moved.Modifiers);
    }

    [Fact]
    public void Move_ADragThatCameBackNearTheOrigin_IsStillADrag()
    {
        _recognizer.Press(PointerButton.Right, Origin, KeyModifiers.None);
        _recognizer.Move(new(40, 10));
        _recognizer.Move(Origin);

        Assert.Equal(GestureKind.DragEnd, _recognizer.Release(PointerButton.Right, Origin).Kind);
    }

    [Fact]
    public void Move_LeftDragWithAnActionToDrag_StartsTheDrag()
    {
        _context.Draggable.Add(PointerButton.Left);
        _recognizer.Press(PointerButton.Left, Origin, KeyModifiers.None);

        Assert.Equal(GestureKind.DragStart, _recognizer.Move(new(15, 10)).Kind);
    }

    [Fact]
    public void Release_LeftDragWithNoActionAndAnActiveTool_IsAClickAtThePointOfThePress()
    {
        _context.ToolActive = true;
        _recognizer.Press(PointerButton.Left, Origin, KeyModifiers.None);

        Assert.Equal(GestureKind.None, _recognizer.Move(new(15, 10)).Kind);
        var released = _recognizer.Release(PointerButton.Left, new(15, 10));

        Assert.Equal(GestureKind.Click, released.Kind);
        Assert.Equal(Origin, released.Position);
    }

    [Fact]
    public void Release_LeftDragWithNoActionAndNoTool_DoesNothing()
    {
        _recognizer.Press(PointerButton.Left, Origin, KeyModifiers.None);

        Assert.Equal(GestureKind.None, _recognizer.Move(new(15, 10)).Kind);
        Assert.Equal(GestureKind.None, _recognizer.Release(PointerButton.Left, new(15, 10)).Kind);
    }

    [Fact]
    public void Release_APressOverTheInterface_GivesNoGestureAtAll()
    {
        _recognizer.Press(PointerButton.Left, Origin, KeyModifiers.None, overInterface: true);

        Assert.Equal(GestureKind.None, _recognizer.Move(new(100, 100)).Kind);
        Assert.Equal(GestureKind.None, _recognizer.Move(new(200, 100)).Kind);
        Assert.Equal(GestureKind.None, _recognizer.Release(PointerButton.Left, new(200, 100)).Kind);
    }

    [Fact]
    public void LoseFocus_InTheMiddleOfADrag_CancelsItAndTheReleaseDoesNothing()
    {
        _recognizer.Press(PointerButton.Right, Origin, KeyModifiers.None);
        _recognizer.Move(new(30, 10));

        Assert.Equal(GestureKind.Cancelled, _recognizer.LoseFocus().Kind);
        Assert.Equal(GestureKind.None, _recognizer.Move(new(50, 10)).Kind);
        Assert.Equal(GestureKind.None, _recognizer.Release(PointerButton.Right, new(50, 10)).Kind);
    }

    [Fact]
    public void LoseFocus_WithNothingInProgress_DoesNothing()
    {
        Assert.Equal(GestureKind.None, _recognizer.LoseFocus().Kind);
    }

    [Fact]
    public void LoseFocus_ReleasesTheHeldKeysAndAFreshGestureWorksAfterwards()
    {
        _recognizer.KeyHeld("AltLeft", true);
        _recognizer.KeyHeld("KeyW", true);
        Assert.True(_recognizer.IsHeld("AltLeft"));

        _recognizer.LoseFocus();

        Assert.False(_recognizer.IsHeld("AltLeft"));
        Assert.False(_recognizer.IsHeld("KeyW"));
        _recognizer.Press(PointerButton.Right, Origin, KeyModifiers.None);
        Assert.Equal(GestureKind.Click, _recognizer.Release(PointerButton.Right, Origin).Kind);
    }

    [Fact]
    public void KeyHeld_ReleasingAKey_ItIsNoLongerHeld()
    {
        _recognizer.KeyHeld("KeyW", true);
        _recognizer.KeyHeld("KeyW", false);

        Assert.False(_recognizer.IsHeld("KeyW"));
    }

    [Fact]
    public void Release_TwoClicksInTimeAndNearEachOther_AreAClickAndThenADoubleClick()
    {
        _context.DoubleClickable.Add(PointerButton.Left);

        Assert.Equal(GestureKind.Click, ClickAt(Origin, PointerButton.Left).Kind);
        _time.Now += TimeSpan.FromSeconds(0.2);
        var second = ClickAt(new(12, 10), PointerButton.Left);

        Assert.Equal(GestureKind.DoubleClick, second.Kind);
    }

    [Fact]
    public void Release_TheSecondClickTooLate_IsAnotherClick()
    {
        _context.DoubleClickable.Add(PointerButton.Left);
        ClickAt(Origin, PointerButton.Left);
        _time.Now += TimeSpan.FromSeconds(0.4);

        Assert.Equal(GestureKind.Click, ClickAt(Origin, PointerButton.Left).Kind);
    }

    [Fact]
    public void Release_TheSecondClickTooFar_IsAnotherClick()
    {
        _context.DoubleClickable.Add(PointerButton.Left);
        ClickAt(Origin, PointerButton.Left);
        _time.Now += TimeSpan.FromSeconds(0.1);

        Assert.Equal(GestureKind.Click, ClickAt(new(14, 10), PointerButton.Left).Kind);
    }

    [Fact]
    public void Release_TheSecondClickWithAnotherButton_IsAnotherClick()
    {
        _context.DoubleClickable.Add(PointerButton.Left);
        _context.DoubleClickable.Add(PointerButton.Right);
        ClickAt(Origin, PointerButton.Left);
        _time.Now += TimeSpan.FromSeconds(0.1);

        Assert.Equal(GestureKind.Click, ClickAt(Origin, PointerButton.Right).Kind);
    }

    [Fact]
    public void Release_NothingToDoWithADoubleClick_CountsAsOneMoreClick()
    {
        ClickAt(Origin, PointerButton.Left);
        _time.Now += TimeSpan.FromSeconds(0.1);

        Assert.Equal(GestureKind.Click, ClickAt(Origin, PointerButton.Left).Kind);
    }

    [Fact]
    public void Release_AThirdQuickClick_StartsANewSequence()
    {
        _context.DoubleClickable.Add(PointerButton.Left);
        ClickAt(Origin, PointerButton.Left);
        _time.Now += TimeSpan.FromSeconds(0.1);
        ClickAt(Origin, PointerButton.Left);
        _time.Now += TimeSpan.FromSeconds(0.1);

        Assert.Equal(GestureKind.Click, ClickAt(Origin, PointerButton.Left).Kind);
    }

    [Fact]
    public void Press_AnotherButtonDuringADrag_DoesNothingAndTheDragGoesOn()
    {
        _recognizer.Press(PointerButton.Right, Origin, KeyModifiers.None);
        _recognizer.Move(new(30, 10));

        Assert.Equal(GestureKind.None, _recognizer.Press(PointerButton.Left, new(30, 10), KeyModifiers.None).Kind);
        Assert.Equal(GestureKind.None, _recognizer.Release(PointerButton.Left, new(30, 10)).Kind);
        Assert.Equal(GestureKind.DragMove, _recognizer.Move(new(40, 10)).Kind);
        Assert.Equal(GestureKind.DragEnd, _recognizer.Release(PointerButton.Right, new(40, 10)).Kind);
    }

    [Fact]
    public void Wheel_InTheMiddleOfADrag_Acts()
    {
        _recognizer.Press(PointerButton.Right, Origin, KeyModifiers.None);
        _recognizer.Move(new(30, 10));

        var wheel = GestureRecognizer.Wheel(0.5f, KeyModifiers.Ctrl);

        Assert.Equal(GestureKind.Wheel, wheel.Kind);
        Assert.Equal(0.5f, wheel.Amount);
        Assert.Equal(KeyModifiers.Ctrl, wheel.Modifiers);
        Assert.Equal(GestureKind.DragMove, _recognizer.Move(new(35, 10)).Kind);
    }

    [Fact]
    public void Cancel_InTheMiddleOfADrag_CancelsItAndTheReleaseDoesNothing()
    {
        _recognizer.Press(PointerButton.Right, Origin, KeyModifiers.None);
        _recognizer.Move(new(30, 10));

        Assert.Equal(GestureKind.Cancelled, _recognizer.Cancel().Kind);
        Assert.Equal(GestureKind.None, _recognizer.Release(PointerButton.Right, new(30, 10)).Kind);
    }

    [Fact]
    public void Constructor_AThresholdOrIntervalThatIsNotPositive_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new GestureRecognizer(new(0, 0.3f), _time, _context));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new GestureRecognizer(new(4, 0), _time, _context));
    }

    [Fact]
    public void AWholeGesture_OnItsWarmPath_AllocatesNothing()
    {
        _context.Draggable.Add(PointerButton.Left);
        Cycle();

        var before = GC.GetAllocatedBytesForCurrentThread();
        Cycle();

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private void Cycle()
    {
        _recognizer.KeyHeld("KeyW", true);
        _recognizer.Press(PointerButton.Left, Origin, KeyModifiers.None);
        _recognizer.Move(new(30, 10));
        _recognizer.Move(new(40, 10));
        _recognizer.Release(PointerButton.Left, new(40, 10));
        _recognizer.KeyHeld("KeyW", false);
    }

    private GestureEvent ClickAt(ScreenPoint point, PointerButton button)
    {
        _recognizer.Press(button, point, KeyModifiers.None);
        return _recognizer.Release(button, point);
    }

    private sealed class FakeContext : IGestureContext
    {
        public System.Collections.Generic.HashSet<PointerButton> Draggable { get; } = [PointerButton.Right, PointerButton.Middle];

        public System.Collections.Generic.HashSet<PointerButton> DoubleClickable { get; } = [];

        public bool ToolActive { get; set; }

        public bool HasActiveTool => ToolActive;

        public bool CanAct(PointerButton button, InputGesture gesture, KeyModifiers modifiers) => gesture switch
        {
            InputGesture.Drag => Draggable.Contains(button),
            InputGesture.DoubleClick => DoubleClickable.Contains(button),
            _ => true,
        };
    }
}
