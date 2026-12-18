using System.Linq;
using TheGrass.Game.Valley;
using TheGrass.Presentation.Input;
using Xunit;

namespace TheGrass.Presentation.Tests.Valley;

/// <summary>CA-H019b-9b: the controls of the data in the types of the presentation.</summary>
public sealed class ControlsDataConversionTests
{
    [Fact]
    public void Convert_BaseData_PassesTheBindingValidator()
    {
        var controls = ValleyFixtures.Controls;

        Assert.Empty(BindingValidator.Validate(controls.Catalogue, controls.Bindings, []));
    }

    [Fact]
    public void Convert_BaseData_KeepsTheModifiersAndGesturesOfTheBindings()
    {
        var bindings = ValleyFixtures.Controls.Bindings;

        Assert.Contains(new InputBinding("quick_save", "global", "KeyS", Modifiers: KeyModifiers.Ctrl), bindings);
        Assert.Contains(new InputBinding("warnings_previous", "global", "Tab", Modifiers: KeyModifiers.Shift), bindings);
        Assert.Contains(new InputBinding("pan_drag", "camera", "mouse_right", Gesture: InputGesture.Drag), bindings);
        Assert.Contains(new InputBinding("back", "global", "mouse_right", Gesture: InputGesture.Click), bindings);
    }

    [Fact]
    public void Convert_BaseData_TakesTheGestureThresholdsOfTheData()
    {
        Assert.Equal(new GestureSettings(6f, 0.35f), ValleyFixtures.Controls.Gestures);
    }

    [Fact]
    public void Convert_BaseData_MovementKeysAreTheHeldKeysOfTheCameraContext()
    {
        var keys = ValleyFixtures.Controls.MovementKeys;

        Assert.Equal(
            ["ArrowDown", "ArrowLeft", "ArrowRight", "ArrowUp", "KeyA", "KeyD", "KeyE", "KeyF", "KeyQ", "KeyR", "KeyS", "KeyW"],
            keys.Order());
    }
}
