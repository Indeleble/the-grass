using System;
using System.Collections.Generic;
using System.Linq;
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

    public static ConvertedControls Convert(ControlsData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        var bindings = data.Bindings.Select(BindingOf).ToArray();
        return new ConvertedControls(
            CatalogueOf(data),
            bindings,
            new GestureSettings((float)data.DragThresholdPx, (float)data.DoubleClickIntervalS),
            MovementKeysOf(bindings));
    }

    private static ActionCatalogue CatalogueOf(ControlsData data) => new(
        [.. data.Actions.Select(action => new ActionDefinition(action.Id, action.HasButton))],
        [.. data.Contexts.Select(context => new InputContext(context.Id, context.Level))],
        [.. data.Profiles.Select(profile => new InputProfile(profile.Id, profile.Contexts))],
        data.Inputs.ToHashSet(StringComparer.Ordinal));

    // The base of a key is always its place on the keyboard: the letters of a layout are the business of rule 20.
    private static InputBinding BindingOf(ControlBinding binding) => new(
        binding.Action,
        binding.Context,
        binding.Input,
        KeyBasis.Position,
        binding.Modifiers.Aggregate(KeyModifiers.None, (all, name) => all | Enum.Parse<KeyModifiers>(name, ignoreCase: true)),
        Enum.Parse<InputGesture>(binding.Gesture.Replace("_", string.Empty, StringComparison.Ordinal), ignoreCase: true));

    private static HashSet<string> MovementKeysOf(IEnumerable<InputBinding> bindings) => bindings
        .Where(binding => binding.Context == CameraContext && binding.Gesture == InputGesture.Hold)
        .Select(binding => binding.Input)
        .ToHashSet(StringComparer.Ordinal);
}
