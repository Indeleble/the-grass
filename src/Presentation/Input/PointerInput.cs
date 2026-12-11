namespace TheGrass.Presentation.Input;

public enum PointerButton
{
    Left,
    Right,
    Middle,
}

/// <summary>A point of the window, in pixels.</summary>
public readonly record struct ScreenPoint(float X, float Y);

/// <summary>The thresholds of the gestures; both come from data (camera and controls, parameters).</summary>
public readonly record struct GestureSettings(float DragThresholdPx, float DoubleClickIntervalS);

public enum GestureKind
{
    None,
    Click,
    DoubleClick,
    DragStart,
    DragMove,
    DragEnd,
    Cancelled,
    Wheel,
}

/// <summary>
/// What a pointer input became. <see cref="Origin"/> is where the button went down; <see cref="Position"/> is the
/// cursor now (for a click that was a drag with nothing to drag, the point of the press). <see cref="Amount"/> is
/// the size of a wheel step, possibly fractional.
/// </summary>
public readonly record struct GestureEvent(
    GestureKind Kind,
    PointerButton Button = PointerButton.Left,
    ScreenPoint Origin = default,
    ScreenPoint Position = default,
    KeyModifiers Modifiers = KeyModifiers.None,
    float Amount = 0);

/// <summary>What the current mode can do with a gesture, asked when a button goes down.</summary>
public interface IGestureContext
{
    /// <summary>Whether some action of the profile can act on this gesture, with its condition met.</summary>
    bool CanAct(PointerButton button, InputGesture gesture, KeyModifiers modifiers);

    /// <summary>Whether a tool is active, which turns a drag with no action into a click.</summary>
    bool HasActiveTool { get; }
}
