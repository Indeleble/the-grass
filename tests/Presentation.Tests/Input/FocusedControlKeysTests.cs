using TheGrass.Presentation.Input;
using Xunit;

namespace TheGrass.Presentation.Tests.Input;

// The codes are those of the engine adapter's key map.
public sealed class FocusedControlKeysTests
{
    [Theory]
    [InlineData("Enter")]
    [InlineData("NumpadEnter")]
    public void For_ConfirmKeyWithAControlFocused_ReleasesTheFocus(string code) =>
        Assert.Equal(FocusedKeyResponse.ReleaseFocus, FocusedControlKeys.For(code, textFieldFocused: false));

    [Theory]
    [InlineData("Space")]
    [InlineData("Tab")]
    [InlineData("ArrowUp")]
    [InlineData("ArrowDown")]
    [InlineData("ArrowLeft")]
    [InlineData("ArrowRight")]
    public void For_NavigationKeyWithAControlFocused_IsConsumed(string code) =>
        Assert.Equal(FocusedKeyResponse.Consume, FocusedControlKeys.For(code, textFieldFocused: false));

    [Theory]
    [InlineData("KeyZ")]
    [InlineData("Escape")]
    [InlineData("Backspace")]
    [InlineData("Numpad8")]
    [InlineData("enter")]
    [InlineData("")]
    public void For_OtherKey_IsLeftToTheControl(string code) =>
        Assert.Equal(FocusedKeyResponse.Leave, FocusedControlKeys.For(code, textFieldFocused: false));

    [Theory]
    [InlineData("Enter")]
    [InlineData("NumpadEnter")]
    [InlineData("Space")]
    [InlineData("Tab")]
    [InlineData("ArrowLeft")]
    public void For_KeyInATextField_IsLeftToTheField(string code) =>
        Assert.Equal(FocusedKeyResponse.Leave, FocusedControlKeys.For(code, textFieldFocused: true));
}
