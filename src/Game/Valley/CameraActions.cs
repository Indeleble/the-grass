using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;

namespace TheGrass.Game.Valley;

/// <summary>From the keys and the wheel to what the camera does: the moves held, the zoom steps and what a button can drag.</summary>
public sealed class CameraActions : IGestureContext
{
    // The ids of behaviour of the camera context: what each one does is code, which keys give it is data.
    private static readonly Dictionary<string, CameraMoves> MoveOfAction = new(StringComparer.Ordinal)
    {
        ["pan_forward"] = CameraMoves.Forward,
        ["pan_back"] = CameraMoves.Back,
        ["pan_left"] = CameraMoves.Left,
        ["pan_right"] = CameraMoves.Right,
        ["rotate_left"] = CameraMoves.RotateLeft,
        ["rotate_right"] = CameraMoves.RotateRight,
        ["pitch_up"] = CameraMoves.TiltUp,
        ["pitch_down"] = CameraMoves.TiltDown,
    };

    private static readonly Dictionary<string, double> StepsOfAction = new(StringComparer.Ordinal)
    {
        ["zoom_in"] = 1,
        ["zoom_out"] = -1,
    };

    private const string ZoomWheel = "zoom_wheel";
    private const string WheelInput = "mouse_wheel";

    // Technical value: the id of the action "back" in the controls of data/ (story 081b).
    private const string BackAction = "back";

    // Actions of the camera context that the camera does not run yet: following a colonist and the adaptive rate.
    private static readonly string[] Other = ["pan_drag", "orbit", ZoomWheel, "stop_following", "toggle_adaptive_rate"];

    private readonly ActionResolver _resolver;
    private readonly InputProfile _profile;
    private readonly IReadOnlyList<InputBinding> _bindings;
    private readonly Dictionary<string, KeyPress> _held = new(StringComparer.Ordinal);
    private readonly IReadOnlySet<string> _movementKeys;

    public CameraActions(ConvertedControls controls, string profileId)
    {
        ArgumentNullException.ThrowIfNull(controls);

        _profile = controls.Catalogue.Profiles.Single(profile => profile.Id == profileId);
        _bindings = controls.Bindings;
        _movementKeys = controls.MovementKeys;
        _resolver = new ActionResolver(controls.Catalogue, controls.Bindings, controls.MovementKeys);
    }

    /// <summary>Every action that data/ binds in the camera context; one that is not here fails a test.</summary>
    public static IReadOnlySet<string> KnownActions { get; } =
        MoveOfAction.Keys.Concat(StepsOfAction.Keys).Concat(Other).ToHashSet(StringComparer.Ordinal);

    /// <summary>There are no tools in the MVP, so a drag with no action is nothing.</summary>
    public bool HasActiveTool => false;

    /// <param name="activeProfile">The profile of the active tool; without one, the camera's own.</param>
    public void KeyChanged(KeyPress press, bool down, InputProfile? activeProfile = null)
    {
        if (!down)
        {
            _held.Remove(press.PhysicalKey);
        }
        else if (activeProfile is null || !IsClaimedBy(activeProfile, press))
        {
            _held[press.PhysicalKey] = press;
        }
    }

    // Rule 15: a movement key whose very modifiers are those of an action of the profile is that action's, and never
    // moves the camera (on AZERTY, Ctrl+Z is on the key that pans forward). Movements are held, so what resolves as
    // a press is always something else.
    private bool IsClaimedBy(InputProfile profile, KeyPress press) =>
        _movementKeys.Contains(press.PhysicalKey)
        && _resolver.TryResolve(profile, press, InputGesture.Press, Unconditioned.Instance, out _);

    /// <summary>Two keys of the same move set one flag, so they never add.</summary>
    public CameraMoves Moves()
    {
        var moves = CameraMoves.None;
        foreach (var press in _held.Values)
        {
            if (_resolver.TryResolve(_profile, press, InputGesture.Hold, Unconditioned.Instance, out var action)
                && MoveOfAction.TryGetValue(action, out var move))
            {
                moves |= move;
            }
        }

        return moves;
    }

    /// <returns>Zoom steps of a key press: positive comes closer. Zero if the key is not a zoom.</returns>
    public double ZoomOfPress(KeyPress press) =>
        _resolver.TryResolve(_profile, press, InputGesture.Press, Unconditioned.Instance, out var action)
        && StepsOfAction.TryGetValue(action, out var steps)
            ? steps
            : 0;

    /// <returns>Zoom steps of the wheel, fractions included; zero if nothing zooms with these modifiers.</returns>
    public double ZoomOfWheel(KeyModifiers modifiers, float amount) =>
        _resolver.TryResolve(_profile, new KeyPress(WheelInput, WheelInput, modifiers), InputGesture.Wheel, Unconditioned.Instance, out var action)
        && action == ZoomWheel
            ? amount
            : 0;

    public void ReleaseAll() => _held.Clear();

    public bool CanAct(PointerButton button, InputGesture gesture, KeyModifiers modifiers)
    {
        var input = InputOf(button);
        return _bindings.Any(binding => binding.Input == input && binding.Gesture == gesture
            && binding.Modifiers == modifiers && _profile.Contexts.Contains(binding.Context));
    }

    /// <summary>Whether a click of this button goes back, as the controls of data/ bind "back" (previa r646 m-1).</summary>
    public bool IsBackClick(PointerButton button, KeyModifiers modifiers)
    {
        var input = InputOf(button);
        return _resolver.TryResolve(_profile, new KeyPress(input, input, modifiers), InputGesture.Click, Unconditioned.Instance, out var action)
            && action == BackAction;
    }

    private static string InputOf(PointerButton button) => button switch
    {
        PointerButton.Left => "mouse_left",
        PointerButton.Right => "mouse_right",
        _ => "mouse_middle",
    };
}
