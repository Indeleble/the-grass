using System;
using System.Collections.Generic;
using TheGrass.Presentation.Time;

namespace TheGrass.Presentation.Input;

/// <summary>
/// Turns pointer events into gestures: click, drag and double click, one mouse gesture at a time (camera and controls,
/// rule 15). Time comes from the injected clock.
/// </summary>
public sealed class GestureRecognizer
{
    private readonly float _thresholdSquared;
    private readonly TimeSpan _doubleClickInterval;
    private readonly IRealTimeSource _time;
    private readonly IGestureContext _context;
    private readonly HashSet<string> _held = new(StringComparer.Ordinal);

    private Phase _phase;
    private PointerButton _button;
    private ScreenPoint _origin;
    private KeyModifiers _modifiers;
    private bool _canDrag;

    private bool _hasLastClick;
    private PointerButton _lastClickButton;
    private ScreenPoint _lastClickOrigin;
    private TimeSpan _lastClickTime;

    public GestureRecognizer(GestureSettings settings, IRealTimeSource time, IGestureContext context)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.DragThresholdPx, nameof(settings));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.DoubleClickIntervalS, nameof(settings));
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(context);

        _thresholdSquared = settings.DragThresholdPx * settings.DragThresholdPx;
        _doubleClickInterval = TimeSpan.FromSeconds(settings.DoubleClickIntervalS);
        _time = time;
        _context = context;
    }

    private enum Phase
    {
        Idle,
        Pressed,
        Dragging,

        // A left drag with no action to drag, with a tool active: when released it is a click where it went down.
        DragAsClick,

        // The button goes on being held but nothing it does counts: over the interface, or after a cancel.
        Ignored,
    }

    /// <summary>A drag is under way: a button held that has not moved yet, or whose drag counts for nothing, is not one.</summary>
    public bool IsDragging => _phase == Phase.Dragging;

    /// <summary>A press over a control of the interface belongs to the control and gives no gesture.</summary>
    public GestureEvent Press(
        PointerButton button, ScreenPoint point, KeyModifiers modifiers, bool overInterface = false)
    {
        // One mouse gesture at a time: a new button during another gesture does nothing.
        if (_phase != Phase.Idle)
        {
            return default;
        }

        (_button, _origin, _modifiers) = (button, point, modifiers);
        _phase = overInterface ? Phase.Ignored : Phase.Pressed;
        // Asked now, when the button goes down, and not when the drag starts.
        _canDrag = button != PointerButton.Left || _context.CanAct(button, InputGesture.Drag, modifiers);
        return default;
    }

    public GestureEvent Move(ScreenPoint point)
    {
        switch (_phase)
        {
            case Phase.Dragging:
                return Drag(GestureKind.DragMove, point);
            case Phase.Pressed when DistanceSquared(_origin, point) >= _thresholdSquared:
                return StartDragging(point);
            default:
                return default;
        }
    }

    public GestureEvent Release(PointerButton button, ScreenPoint point)
    {
        if (_phase == Phase.Idle || button != _button)
        {
            return default;
        }

        var phase = _phase;
        _phase = Phase.Idle;
        return phase switch
        {
            Phase.Pressed => ClickOrDoubleClick(point),
            Phase.DragAsClick => ClickOrDoubleClick(_origin),
            Phase.Dragging => Drag(GestureKind.DragEnd, point),
            _ => default,
        };
    }

    /// <summary>The wheel acts at any time, also in the middle of a drag.</summary>
    public static GestureEvent Wheel(float steps, KeyModifiers modifiers) =>
        new(GestureKind.Wheel, Modifiers: modifiers, Amount: steps);

    /// <summary>
    /// Esc during a drag, or something that takes the mouse: what is held gives neither a drag nor a click any more.
    /// Only a drag under way is told as cancelled.
    /// </summary>
    public GestureEvent Cancel()
    {
        var wasDragging = _phase == Phase.Dragging;
        if (_phase != Phase.Idle)
        {
            _phase = Phase.Ignored;
        }

        return wasDragging ? new GestureEvent(GestureKind.Cancelled, _button, _origin, _origin, _modifiers) : default;
    }

    public void KeyHeld(string physicalKey, bool held)
    {
        if (held)
        {
            _held.Add(physicalKey);
        }
        else
        {
            _held.Remove(physicalKey);
        }
    }

    public bool IsHeld(string physicalKey) => _held.Contains(physicalKey);

    /// <summary>The window lost the focus: every button and held key is released.</summary>
    public GestureEvent LoseFocus()
    {
        _held.Clear();
        _hasLastClick = false;
        var wasDragging = _phase == Phase.Dragging;
        var lost = new GestureEvent(GestureKind.Cancelled, _button, _origin, _origin, _modifiers);
        _phase = Phase.Idle;
        return wasDragging ? lost : default;
    }

    private static float DistanceSquared(ScreenPoint from, ScreenPoint to)
    {
        var x = to.X - from.X;
        var y = to.Y - from.Y;
        return (x * x) + (y * y);
    }

    private GestureEvent StartDragging(ScreenPoint point)
    {
        if (!_canDrag)
        {
            // Only the left button falls back to a click, and only with a tool; without one it does nothing.
            _phase = _context.HasActiveTool ? Phase.DragAsClick : Phase.Ignored;
            return default;
        }

        _phase = Phase.Dragging;
        return Drag(GestureKind.DragStart, point);
    }

    private GestureEvent Drag(GestureKind kind, ScreenPoint point) => new(kind, _button, _origin, point, _modifiers);

    // A second click of the same button, soon and near the first, is a double click if something can act on one.
    private GestureEvent ClickOrDoubleClick(ScreenPoint point)
    {
        var now = _time.Now;
        if (_hasLastClick && _lastClickButton == _button && now - _lastClickTime <= _doubleClickInterval
            && DistanceSquared(_lastClickOrigin, _origin) < _thresholdSquared
            && _context.CanAct(_button, InputGesture.DoubleClick, _modifiers))
        {
            _hasLastClick = false;
            return new GestureEvent(GestureKind.DoubleClick, _button, _origin, point, _modifiers);
        }

        (_hasLastClick, _lastClickButton, _lastClickOrigin, _lastClickTime) = (true, _button, _origin, now);
        return new GestureEvent(GestureKind.Click, _button, _origin, point, _modifiers);
    }
}
