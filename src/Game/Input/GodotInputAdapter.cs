using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Presentation.Input;

namespace TheGrass.Game.Input;

/// <summary>
/// Translates the events of the engine into the input of <c>Presentation</c>, which takes every decision (ADR-0011).
/// The engine's <c>InputMap</c> takes no part. Controls that only decorate or lay out must ignore the mouse, or they
/// count as interface.
/// </summary>
public partial class GodotInputAdapter : Node
{
    private readonly HashSet<string> _heldKeys = new(StringComparer.Ordinal);

    public event Action<KeyPress>? KeyPressed;

    public event Action<string>? KeyReleased;

    public event Action<PointerButton, ScreenPoint, KeyModifiers>? ButtonPressed;

    /// <summary>Also raised for a press that the interface took; the recogniser ignores it.</summary>
    public event Action<PointerButton, ScreenPoint>? ButtonReleased;

    public event Action<ScreenPoint>? PointerMoved;

    /// <summary>Steps are positive towards the player's target (wheel up) and may be fractional.</summary>
    public event Action<float, KeyModifiers, ScreenPoint>? WheelTurned;

    /// <summary>The pointer left the window: its last position is no longer where it is.</summary>
    public event Action? PointerLeft;

    /// <summary>The window lost the focus: every button is up. Held keys are released before this.</summary>
    public event Action? FocusLost;

    /// <summary>A text field has the keyboard, so only the actions of its context may act.</summary>
    public bool TextFieldHasFocus => IsTextField(GetViewport().GuiGetFocusOwner());

    public override void _Ready() => ProcessMode = ProcessModeEnum.Always;

    // Keys, movement and releases are read before the interface so that no control can keep them.
    public override void _Input(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventKey key:
                HandleKey(key);
                break;
            case InputEventMouseMotion motion:
                PointerMoved?.Invoke(PointOf(motion));
                break;
            case InputEventMouseButton { Pressed: false } button when PointerButtonOf(button) is { } released:
                ButtonReleased?.Invoke(released, PointOf(button));
                break;
        }
    }

    // What the interface takes never gets here.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { Pressed: true } button)
        {
            return;
        }

        if (PointerButtonOf(button) is { } pressed)
        {
            ButtonPressed?.Invoke(pressed, PointOf(button), ModifiersOf(button));
        }
        else if (WheelSign(button.ButtonIndex) is var sign && sign != 0
            // The engine lets the wheel through a control that stops the mouse.
            && GetViewport().GuiGetHoveredControl() is null)
        {
            // Zero means that the platform does not report the fraction.
            var size = button.Factor > 0 ? button.Factor : 1;
            WheelTurned?.Invoke(sign * size, ModifiersOf(button), PointOf(button));
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMMouseExit)
        {
            PointerLeft?.Invoke();
            return;
        }

        if (what != NotificationWMWindowFocusOut)
        {
            return;
        }

        foreach (var key in _heldKeys)
        {
            KeyReleased?.Invoke(key);
        }

        _heldKeys.Clear();
        FocusLost?.Invoke();
    }

    private void HandleKey(InputEventKey key)
    {
        var code = KeyCodeMap.PhysicalCode(key.PhysicalKeycode, key.Location);
        if (code is null)
        {
            return;
        }

        KeepFromFocusedControl(code);

        if (!key.Pressed)
        {
            if (_heldKeys.Remove(code))
            {
                KeyReleased?.Invoke(code);
            }
        }
        else if (!key.Echo)
        {
            _heldKeys.Add(code);
            KeyPressed?.Invoke(new KeyPress(code, KeyCodeMap.Letter(key.Keycode), ModifiersOf(key)));
        }
    }

    // Runs in _Input, before the interface gets the key.
    private void KeepFromFocusedControl(string code)
    {
        if (GetViewport().GuiGetFocusOwner() is not { } focused)
        {
            return;
        }

        switch (FocusedControlKeys.For(code, IsTextField(focused)))
        {
            case FocusedKeyResponse.Consume:
                GetViewport().SetInputAsHandled();
                break;
            case FocusedKeyResponse.ReleaseFocus:
                focused.ReleaseFocus();
                break;
        }
    }

    private static bool IsTextField(Control? control) => control is LineEdit or TextEdit;

    private static ScreenPoint PointOf(InputEventMouse mouse) => new(mouse.Position.X, mouse.Position.Y);

    private static KeyModifiers ModifiersOf(InputEventWithModifiers input) =>
        (input.CtrlPressed ? KeyModifiers.Ctrl : KeyModifiers.None)
        | (input.ShiftPressed ? KeyModifiers.Shift : KeyModifiers.None);

    private static PointerButton? PointerButtonOf(InputEventMouseButton button) => button.ButtonIndex switch
    {
        MouseButton.Left => PointerButton.Left,
        MouseButton.Right => PointerButton.Right,
        MouseButton.Middle => PointerButton.Middle,
        _ => null,
    };

    private static int WheelSign(MouseButton button) => button switch
    {
        MouseButton.WheelUp => 1,
        MouseButton.WheelDown => -1,
        _ => 0,
    };
}
