using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Input;
using Xunit;

namespace TheGrass.Presentation.Tests.Input;

// Which action takes a key press (camera and controls, rule 15 and 20).
public class ActionResolverTests
{
    private static readonly ActionCatalogue Catalogue = new(
        [],
        [
            new("global", 1), new("camera", 2), new("selection", 3), new("tools", 3), new("draw", 4),
            new("text_field", InputContext.ExclusiveLevel),
        ],
        [],
        new HashSet<string>());

    private static readonly InputProfile Drawing = new("drawing", ["global", "camera", "tools", "draw"]);
    private static readonly InputProfile Typing = new("typing", ["global", "camera", "text_field"]);

    private static readonly IReadOnlySet<string> MovementKeys =
        new HashSet<string> { "KeyW", "KeyA", "KeyS", "KeyD", "KeyQ", "KeyE", "KeyR", "KeyF" };

    private static readonly InputBinding[] Bindings =
    [
        new("open_roads_tool", "global", "c", KeyBasis.Letter),
        new("pause", "global", "Space"),
        new("slow_speed", "global", "Digit1"),
        new("global_mark", "global", "m", KeyBasis.Letter),
        new("draw_mark", "draw", "m", KeyBasis.Letter),
        new("move_forward", "camera", "KeyW", Gesture: InputGesture.Hold),
        new("tilt_up", "camera", "KeyR", Gesture: InputGesture.Hold),
        new("undo", "tools", "z", KeyBasis.Letter, KeyModifiers.Ctrl),
        new("respect_roads", "tools", "KeyR", KeyBasis.Position, KeyModifiers.Ctrl),
        new("apply_text", "text_field", "Enter"),
    ];

    private readonly FakeConditions _conditions = new();
    private readonly ActionResolver _resolver = new(Catalogue, Bindings, MovementKeys);

    [Fact]
    public void TryResolve_ActionsOfLevelFourAndOneOnTheSameKey_TheHigherLevelActs()
    {
        Assert.Equal("draw_mark", Resolve(Drawing, Letter("m")));
    }

    [Fact]
    public void TryResolve_TheHigherLevelCannotAct_TheLowerLevelActs()
    {
        _conditions.Unmet.Add("draw_mark");

        Assert.Equal("global_mark", Resolve(Drawing, Letter("m")));
    }

    [Fact]
    public void TryResolve_NoActionCanAct_FindsNothing()
    {
        _conditions.Unmet.Add("draw_mark");
        _conditions.Unmet.Add("global_mark");

        Assert.Null(Resolve(Drawing, Letter("m")));
    }

    [Fact]
    public void TryResolve_AKeyWithNoBinding_FindsNothing()
    {
        Assert.Null(Resolve(Drawing, Letter("j")));
    }

    [Theory]
    [InlineData("c")]
    [InlineData("m")]
    public void TryResolve_WithAnExclusiveContextOpen_NoActionOfTheOtherLevelsActs(string letter)
    {
        Assert.Null(Resolve(Typing, Letter(letter)));
        Assert.Null(Resolve(Typing, new KeyPress("Space", " ")));
        Assert.Null(Resolve(Typing, new KeyPress("Digit1", "1")));
    }

    [Fact]
    public void TryResolve_WithAnExclusiveContextOpen_ItsOwnKeysAct()
    {
        Assert.Equal("apply_text", Resolve(Typing, new KeyPress("Enter", "\n")));
    }

    [Theory]
    [InlineData(KeyModifiers.Ctrl)]
    [InlineData(KeyModifiers.Shift)]
    [InlineData(KeyModifiers.Ctrl | KeyModifiers.Shift)]
    public void TryResolve_AMovementKeyHeldWithModifiers_KeepsMoving(KeyModifiers modifiers)
    {
        var press = new KeyPress("KeyW", "w", modifiers);

        Assert.Equal("move_forward", Resolve(Drawing, press, InputGesture.Hold));
    }

    [Fact]
    public void TryResolve_AMovementKeyWithModifiersThatTheProfileAssigns_BelongsToThatAction()
    {
        var press = new KeyPress("KeyR", "r", KeyModifiers.Ctrl);

        Assert.Equal("respect_roads", Resolve(Drawing, press));
    }

    [Fact]
    public void TryResolve_ThatActionCannotAct_TheKeyDoesNotFallBackToMovement()
    {
        _conditions.Unmet.Add("respect_roads");
        var press = new KeyPress("KeyR", "r", KeyModifiers.Ctrl);

        Assert.Null(Resolve(Drawing, press));
        Assert.Null(Resolve(Drawing, press, InputGesture.Hold));
    }

    [Fact]
    public void TryResolve_AMovementKeyWithModifiersNobodyAssigns_IsStillMovement()
    {
        var press = new KeyPress("KeyR", "r", KeyModifiers.Shift);

        Assert.Equal("tilt_up", Resolve(Drawing, press, InputGesture.Hold));
    }

    [Fact]
    public void TryResolve_AzertyPhysicalWWithLetterZ_Moves()
    {
        Assert.Equal("move_forward", Resolve(Drawing, new KeyPress("KeyW", "z"), InputGesture.Hold));
    }

    [Fact]
    public void TryResolve_AzertyCtrlWithTheLetterZ_Undoes()
    {
        var press = new KeyPress("KeyW", "z", KeyModifiers.Ctrl);

        Assert.Equal("undo", Resolve(Drawing, press));
        Assert.Null(Resolve(Drawing, press, InputGesture.Hold));
    }

    [Fact]
    public void TryResolve_AzertyCtrlZWithNothingToUndo_DoesNotMoveTheCamera()
    {
        _conditions.Unmet.Add("undo");

        Assert.Null(Resolve(Drawing, new KeyPress("KeyW", "z", KeyModifiers.Ctrl)));
        Assert.Null(Resolve(Drawing, new KeyPress("KeyW", "z", KeyModifiers.Ctrl), InputGesture.Hold));
    }

    [Fact]
    public void TryResolve_AzertyCtrlWithThePhysicalZAndTheLetterW_UndoesNothing()
    {
        Assert.Null(Resolve(Drawing, new KeyPress("KeyZ", "w", KeyModifiers.Ctrl)));
    }

    [Fact]
    public void TryResolve_AKeyOfAnotherGesture_IsNotTheSameInput()
    {
        Assert.Null(Resolve(Drawing, new KeyPress("KeyW", "w"), InputGesture.Press));
    }

    [Fact]
    public void TryResolve_OnItsWarmPath_AllocatesNothing()
    {
        var press = new KeyPress("KeyW", "z", KeyModifiers.Ctrl);
        _ = Resolve(Drawing, press);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var count = 0; count < 100; count++)
        {
            _resolver.TryResolve(Drawing, press, InputGesture.Press, _conditions, out _);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static KeyPress Letter(string letter) => new("Key" + letter.ToUpperInvariant(), letter);

    private string? Resolve(InputProfile profile, KeyPress press, InputGesture gesture = InputGesture.Press) =>
        _resolver.TryResolve(profile, press, gesture, _conditions, out var action) ? action : null;

    private sealed class FakeConditions : IActionConditions
    {
        public HashSet<string> Unmet { get; } = [];

        public bool IsMet(string action) => !Unmet.Contains(action);
    }
}
