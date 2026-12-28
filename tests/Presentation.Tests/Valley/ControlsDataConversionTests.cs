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

        Assert.Contains(new InputBinding("quick_save", "global", "s", KeyBasis.Letter, KeyModifiers.Ctrl), bindings);
        Assert.Contains(new InputBinding("warnings_previous", "global", "Tab", Modifiers: KeyModifiers.Shift), bindings);
        Assert.Contains(new InputBinding("pan_drag", "camera", "mouse_right", Gesture: InputGesture.Drag), bindings);
        Assert.Contains(new InputBinding("back", "global", "mouse_right", Gesture: InputGesture.Click), bindings);
    }

    // Camera and controls, rule 20 (story tools 088d3b4).
    [Theory]
    [InlineData("tool_roads", "c")]
    [InlineData("tool_terrain", "t")]
    [InlineData("layers_toggle", "l")]
    [InlineData("north_up", "b")]
    [InlineData("stop_following", "g")]
    [InlineData("toggle_adaptive_rate", "g")]
    [InlineData("magnet_toggle", "i")]
    [InlineData("plan_mode_toggle", "m")]
    [InlineData("curve_three_points_toggle", "x")]
    [InlineData("cancel_last_order", "z")]
    public void Convert_BaseData_NamesTheOtherLettersByTheirLetter(string action, string letter)
    {
        var binding = ValleyFixtures.Controls.Bindings.Single(binding => binding.Action == action);

        Assert.Equal((KeyBasis.Letter, letter), (binding.Basis, binding.Input));
    }

    [Theory]
    [InlineData("rotate_left", "KeyQ")]
    [InlineData("pitch_up", "KeyR")]
    [InlineData("speed_1", "Digit1")]
    [InlineData("controls_help", "F12")]
    [InlineData("height_step_up", "PageUp")]
    [InlineData("warnings_list_toggle", "Backquote")]
    public void Convert_BaseData_NamesTheRestByTheirPlace(string action, string input)
    {
        var binding = ValleyFixtures.Controls.Bindings.Single(binding => binding.Action == action);

        Assert.Equal((KeyBasis.Position, input), (binding.Basis, binding.Input));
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
