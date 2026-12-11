using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Presentation.Input;

/// <summary>Whether an action can act now; the system that knows is behind it, and the resolver does not see it.</summary>
public interface IActionConditions
{
    bool IsMet(string action);
}

/// <summary>
/// Finds the action of a key press by levels, from the highest to the lowest, with the first that can act keeping it
/// (camera and controls, rule 15).
/// </summary>
public sealed class ActionResolver
{
    private const int LowestLevel = 1;

    private readonly InputBinding[] _bindings;
    private readonly int[] _levels;
    private readonly string[] _exclusiveContexts;
    private readonly IReadOnlySet<string> _movementKeys;

    /// <param name="movementKeys">Physical keys that move the camera and so ignore Ctrl and Shift (rule 15).</param>
    public ActionResolver(
        ActionCatalogue catalogue, IReadOnlyList<InputBinding> bindings, IReadOnlySet<string> movementKeys)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(movementKeys);

        _bindings = [.. bindings];
        _levels = new int[_bindings.Length];
        for (var index = 0; index < _bindings.Length; index++)
        {
            _levels[index] = LevelOf(catalogue, _bindings[index].Context);
        }

        _exclusiveContexts = [.. catalogue.Contexts.Where(context => context.Level == InputContext.ExclusiveLevel).Select(context => context.Id)];
        _movementKeys = movementKeys;
    }

    /// <returns>False if no action takes the press.</returns>
    public bool TryResolve(
        InputProfile profile, KeyPress press, InputGesture gesture, IActionConditions conditions, out string action)
    {
        var lowest = HasExclusiveContext(profile) ? InputContext.ExclusiveLevel : LowestLevel;
        if (TryResolveExact(profile, press, gesture, conditions, lowest, out action, out var claimed))
        {
            return true;
        }

        // An action of the profile that has this key with these very modifiers owns the press, even if it cannot act.
        return !claimed
            && _movementKeys.Contains(press.PhysicalKey)
            && TryResolveMovement(profile, press, gesture, conditions, lowest, out action);
    }

    private bool TryResolveExact(
        InputProfile profile, KeyPress press, InputGesture gesture, IActionConditions conditions, int lowest,
        out string action, out bool claimed)
    {
        claimed = false;
        for (var level = InputContext.ExclusiveLevel; level >= lowest; level--)
        {
            for (var index = 0; index < _bindings.Length; index++)
            {
                ref readonly var binding = ref _bindings[index];
                if (_levels[index] != level || !IsKeyOf(binding, press) || binding.Modifiers != press.Modifiers
                    || !IsInProfile(profile, binding.Context))
                {
                    continue;
                }

                claimed = true;
                if (binding.Gesture == gesture && conditions.IsMet(binding.Action))
                {
                    action = binding.Action;
                    return true;
                }
            }
        }

        action = string.Empty;
        return false;
    }

    private bool TryResolveMovement(
        InputProfile profile, KeyPress press, InputGesture gesture, IActionConditions conditions, int lowest,
        out string action)
    {
        for (var level = InputContext.ExclusiveLevel; level >= lowest; level--)
        {
            for (var index = 0; index < _bindings.Length; index++)
            {
                ref readonly var binding = ref _bindings[index];
                if (_levels[index] == level && binding.Basis == KeyBasis.Position && IsKeyOf(binding, press)
                    && binding.Modifiers == KeyModifiers.None && binding.Gesture == gesture
                    && IsInProfile(profile, binding.Context) && conditions.IsMet(binding.Action))
                {
                    action = binding.Action;
                    return true;
                }
            }
        }

        action = string.Empty;
        return false;
    }

    private static bool IsKeyOf(in InputBinding binding, in KeyPress press) => binding.Basis == KeyBasis.Position
        ? string.Equals(binding.Input, press.PhysicalKey, StringComparison.Ordinal)
        : string.Equals(binding.Input, press.Letter, StringComparison.OrdinalIgnoreCase);

    private static bool IsInProfile(InputProfile profile, string context)
    {
        for (var index = 0; index < profile.Contexts.Count; index++)
        {
            if (profile.Contexts[index] == context)
            {
                return true;
            }
        }

        return false;
    }

    // An exclusive context is the only one that acts while it is in the profile.
    private bool HasExclusiveContext(InputProfile profile)
    {
        foreach (var exclusive in _exclusiveContexts)
        {
            if (IsInProfile(profile, exclusive))
            {
                return true;
            }
        }

        return false;
    }

    private static int LevelOf(ActionCatalogue catalogue, string context)
    {
        foreach (var known in catalogue.Contexts)
        {
            if (known.Id == context)
            {
                return known.Level;
            }
        }

        throw new ArgumentException($"A binding uses the unknown context '{context}'.", nameof(catalogue));
    }
}
