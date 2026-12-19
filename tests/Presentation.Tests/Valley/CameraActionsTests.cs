using System.Linq;
using TheGrass.Game.Valley;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using Xunit;

namespace TheGrass.Presentation.Tests.Valley;

/// <summary>CA-H019b-10a and 10b: from keys and wheel to the moves and the zoom steps.</summary>
public sealed class CameraActionsTests
{
    private static readonly KeyPress W = new("KeyW", "w");
    private static readonly KeyPress ArrowUp = new("ArrowUp", "ArrowUp");

    private static CameraActions Actions() => new(ValleyFixtures.Controls, ValleyFixtures.Profile);

    private static CameraActions Holding(params KeyPress[] keys)
    {
        var actions = Actions();
        foreach (var key in keys)
        {
            actions.KeyChanged(key, down: true);
        }

        return actions;
    }

    [Theory]
    [InlineData("KeyW", CameraMoves.Forward)]
    [InlineData("ArrowUp", CameraMoves.Forward)]
    [InlineData("KeyS", CameraMoves.Back)]
    [InlineData("KeyA", CameraMoves.Left)]
    [InlineData("KeyD", CameraMoves.Right)]
    [InlineData("KeyQ", CameraMoves.RotateLeft)]
    [InlineData("KeyE", CameraMoves.RotateRight)]
    [InlineData("KeyR", CameraMoves.TiltUp)]
    [InlineData("KeyF", CameraMoves.TiltDown)]
    public void Moves_HeldKey_GivesItsMove(string key, CameraMoves expected)
    {
        Assert.Equal(expected, Holding(new KeyPress(key, key)).Moves());
    }

    [Fact]
    public void Moves_TwoKeysOfTheSameAction_DoNotAdd()
    {
        Assert.Equal(CameraMoves.Forward, Holding(W, ArrowUp).Moves());
    }

    [Fact]
    public void Moves_KeysOfDifferentActions_Combine()
    {
        Assert.Equal(CameraMoves.Forward | CameraMoves.Right, Holding(W, new KeyPress("KeyD", "d")).Moves());
    }

    [Fact]
    public void Moves_MovementKeyWithControl_StillMoves()
    {
        Assert.Equal(CameraMoves.Forward, Holding(W with { Modifiers = KeyModifiers.Ctrl }).Moves());
    }

    [Fact]
    public void Moves_ReleasedKey_GivesNone()
    {
        var actions = Holding(W);

        actions.KeyChanged(W, down: false);

        Assert.Equal(CameraMoves.None, actions.Moves());
    }

    [Fact]
    public void Moves_AfterReleaseAll_GivesNone()
    {
        var actions = Holding(W, ArrowUp);

        actions.ReleaseAll();

        Assert.Equal(CameraMoves.None, actions.Moves());
    }

    [Theory]
    [InlineData("Equal", 1)]
    [InlineData("NumpadAdd", 1)]
    [InlineData("Minus", -1)]
    [InlineData("NumpadSubtract", -1)]
    [InlineData("KeyW", 0)]
    public void ZoomOfPress_GivesOneStepWithItsSign(string key, double expected)
    {
        Assert.Equal(expected, Actions().ZoomOfPress(new KeyPress(key, key)));
    }

    [Theory]
    [InlineData(1f, 1)]
    [InlineData(-2.5f, -2.5)]
    [InlineData(0.25f, 0.25)]
    public void ZoomOfWheel_KeepsTheFractionAndTheSign(float amount, double expected)
    {
        Assert.Equal(expected, Actions().ZoomOfWheel(KeyModifiers.None, amount));
    }

    [Fact]
    public void ZoomOfWheel_WithAModifierNoActionHas_GivesNothing()
    {
        Assert.Equal(0, Actions().ZoomOfWheel(KeyModifiers.Ctrl, 1));
    }

    [Theory]
    [InlineData(PointerButton.Right, InputGesture.Drag, true)]
    [InlineData(PointerButton.Middle, InputGesture.Drag, true)]
    [InlineData(PointerButton.Left, InputGesture.Drag, false)]
    [InlineData(PointerButton.Right, InputGesture.DoubleClick, false)]
    public void CanAct_OnlyForWhatTheProfileBinds(PointerButton button, InputGesture gesture, bool expected)
    {
        Assert.Equal(expected, Actions().CanAct(button, gesture, KeyModifiers.None));
    }

    [Fact]
    public void HasActiveTool_IsFalseInTheMvp()
    {
        Assert.False(Actions().HasActiveTool);
    }

    // An action of the camera that data has and the map does not know, or the other way round, is not ignored.
    [Fact]
    public void KnownActions_AreExactlyTheActionsBoundInTheCameraContext()
    {
        var inData = ValleyFixtures.Controls.Bindings
            .Where(binding => binding.Context == ControlsDataConversion.CameraContext)
            .Select(binding => binding.Action)
            .Distinct()
            .Order();

        Assert.Equal(inData, CameraActions.KnownActions.Order());
    }
}
