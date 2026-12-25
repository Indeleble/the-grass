using System;

namespace TheGrass.Presentation.Input;

/// <summary>What the adapter does with a key while a control of the interface has the focus.</summary>
public enum FocusedKeyResponse
{
    /// <summary>The control keeps both the focus and the key.</summary>
    Leave,

    /// <summary>The key is marked as handled, so that the control cannot use it.</summary>
    Consume,

    /// <summary>The control loses the focus and the key goes on to the tools.</summary>
    ReleaseFocus,
}

/// <summary>Which keys of the game a focused control must not take for itself.</summary>
public static class FocusedControlKeys
{
    /// <param name="code">The physical key code, as the bindings name it.</param>
    public static FocusedKeyResponse For(string code, bool textFieldFocused) => throw new NotImplementedException();
}
