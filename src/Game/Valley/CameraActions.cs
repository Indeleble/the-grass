#pragma warning disable CA1822 // Stub of the first commit: the implementation follows.
using System.Collections.Generic;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;

namespace TheGrass.Game.Valley;

/// <summary>From the keys and the wheel to what the camera does: the moves held, the zoom steps and what a button can drag.</summary>
public sealed class CameraActions : IGestureContext
{
    public CameraActions(ConvertedControls controls, string profileId)
    {
    }

    /// <summary>Every action that data/ binds in the camera context; one that is not here fails a test.</summary>
    public static IReadOnlySet<string> KnownActions { get; } = new HashSet<string>();

    public bool HasActiveTool => false;

    public void KeyChanged(KeyPress press, bool down)
    {
    }

    public CameraMoves Moves() => CameraMoves.None;

    public double ZoomOfPress(KeyPress press) => 0;

    public double ZoomOfWheel(KeyModifiers modifiers, float amount) => 0;

    public void ReleaseAll()
    {
    }

    public bool CanAct(PointerButton button, InputGesture gesture, KeyModifiers modifiers) => false;
}
