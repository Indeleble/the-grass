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
    /// <param name="textFieldFocused">A text field keeps every key: it writes with them.</param>
    public static FocusedKeyResponse For(string code, bool textFieldFocused) => code switch
    {
        _ when textFieldFocused => FocusedKeyResponse.Leave,

        // Not consumed: the tools read it after the interface, so only the control has to let go.
        "Enter" or "NumpadEnter" => FocusedKeyResponse.ReleaseFocus,

        // The keys a focused control would otherwise use for itself (camera and controls, edge cases).
        "Space" or "Tab" or "ArrowUp" or "ArrowDown" or "ArrowLeft" or "ArrowRight" => FocusedKeyResponse.Consume,
        _ => FocusedKeyResponse.Leave,
    };
}
