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

        var movementKeys = MovementKeysOf(data);
        return new ConvertedControls(
            CatalogueOf(data),
            data.Bindings.Select(binding => BindingOf(binding, movementKeys)).ToArray(),
            new GestureSettings((float)data.DragThresholdPx, (float)data.DoubleClickIntervalS),
            movementKeys);
    }

    private static ActionCatalogue CatalogueOf(ControlsData data) => new(
        [.. data.Actions.Select(action => new ActionDefinition(action.Id, action.HasButton))],
        [.. data.Contexts.Select(context => new InputContext(context.Id, context.Level))],
        [.. data.Profiles.Select(profile => new InputProfile(profile.Id, profile.Contexts))],
        data.Inputs.Concat(data.Inputs.Where(IsLetterKey).Select(LetterOf)).ToHashSet(StringComparer.Ordinal));

    private static InputBinding BindingOf(ControlBinding binding, HashSet<string> movementKeys)
    {
        var modifiers = binding.Modifiers.Aggregate(
            KeyModifiers.None, (all, name) => all | Enum.Parse<KeyModifiers>(name, ignoreCase: true));
        var gesture = Enum.Parse<InputGesture>(
            binding.Gesture.Replace("_", string.Empty, StringComparison.Ordinal), ignoreCase: true);
        // Rule 20: data/ writes every key by its place; a letter that is not a plain movement key is named by what
        // the layout of the player prints on it, so that its name can be remembered.
        var byLetter = IsLetterKey(binding.Input)
            && (modifiers.HasFlag(KeyModifiers.Ctrl) || !movementKeys.Contains(binding.Input));

        return new InputBinding(
            binding.Action,
            binding.Context,
            byLetter ? LetterOf(binding.Input) : binding.Input,
            byLetter ? KeyBasis.Letter : KeyBasis.Position,
            modifiers,
            gesture);
    }

    // The UI Events codes of the letter keys are "KeyA" to "KeyZ".
    private static bool IsLetterKey(string input) =>
        input.Length == 4 && input.StartsWith("Key", StringComparison.Ordinal);

    private static string LetterOf(string input) => char.ToLowerInvariant(input[^1]).ToString();

    private static HashSet<string> MovementKeysOf(ControlsData data) => data.Bindings
        .Where(binding => binding.Context == CameraContext && binding.Gesture == "hold")
        .Select(binding => binding.Input)
        .ToHashSet(StringComparer.Ordinal);
}
