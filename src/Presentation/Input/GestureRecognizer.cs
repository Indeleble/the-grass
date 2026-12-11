using System;
using TheGrass.Presentation.Time;

namespace TheGrass.Presentation.Input;

/// <summary>
/// Turns pointer events into gestures: click, drag and double click, one mouse gesture at a time (camera and controls,
/// rule 15). Time comes from the injected clock.
/// </summary>
public sealed class GestureRecognizer
{
    public GestureRecognizer(GestureSettings settings, IRealTimeSource time, IGestureContext context)
    {
    }

    /// <summary>A press over a control of the interface belongs to the control and gives no gesture.</summary>
    public GestureEvent Press(
        PointerButton button, ScreenPoint point, KeyModifiers modifiers, bool overInterface = false) =>
        throw new NotImplementedException();

    public GestureEvent Move(ScreenPoint point) => throw new NotImplementedException();

    public GestureEvent Release(PointerButton button, ScreenPoint point) => throw new NotImplementedException();

    /// <summary>The wheel acts at any time, also in the middle of a drag.</summary>
    public GestureEvent Wheel(float steps, KeyModifiers modifiers) => throw new NotImplementedException();

    /// <summary>Esc during a drag.</summary>
    public GestureEvent Cancel() => throw new NotImplementedException();

    public void KeyHeld(string physicalKey, bool held) => throw new NotImplementedException();

    public bool IsHeld(string physicalKey) => throw new NotImplementedException();

    /// <summary>The window lost the focus: every button and held key is released.</summary>
    public GestureEvent LoseFocus() => throw new NotImplementedException();
}
