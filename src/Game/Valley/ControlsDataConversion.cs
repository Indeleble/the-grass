using System.Collections.Generic;
using TheGrass.Content;
using TheGrass.Presentation.Input;

namespace TheGrass.Game.Valley;

/// <summary>The controls of data/ in the types of the presentation.</summary>
public sealed record ConvertedControls(
    ActionCatalogue Catalogue,
    IReadOnlyList<InputBinding> Bindings,
    GestureSettings Gestures,
    IReadOnlySet<string> MovementKeys);

/// <summary>Turns the default controls of data/ into the catalogue, bindings and thresholds of the presentation.</summary>
public static class ControlsDataConversion
{
    /// <summary>The context whose held keys move the camera, so that they ignore Ctrl and Shift (rule 15).</summary>
    public const string CameraContext = "camera";

    public static ConvertedControls Convert(ControlsData data) => new(
        new ActionCatalogue([], [], [], new HashSet<string>()),
        [],
        default,
        new HashSet<string>());
}
