using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Presentation.Input;

/// <summary>Checks the base bindings when the game starts (camera and controls, rules 16 and 20).</summary>
public static class BindingValidator
{
    /// <returns>One message per fault, each naming the action and the input; empty if the bindings are valid.</returns>
    public static IReadOnlyList<string> Validate(
        ActionCatalogue catalogue,
        IReadOnlyList<InputBinding> bindings,
        IReadOnlyList<KeyboardLayout> layouts)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(layouts);

        var faults = new List<string>();
        CheckActionsHaveAnInput(catalogue, bindings, faults);
        var usable = bindings.Where(binding => CheckReferences(catalogue, binding, faults)).ToList();
        ReportConflicts(catalogue, usable, binding => SymbolicIdentity(binding), mixedBasisOnly: false, "", faults);
        faults.AddRange(LayoutFaults(catalogue, layouts));
        foreach (var layout in layouts)
        {
            CheckLayout(catalogue, usable, layout, faults);
        }

        return faults.Distinct().ToList();
    }

    /// <returns>The faults of the layouts themselves, which <see cref="Validate"/> reports too.</returns>
    public static IReadOnlyList<string> LayoutFaults(ActionCatalogue catalogue, IReadOnlyList<KeyboardLayout> layouts)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(layouts);

        var faults = new List<string>();
        foreach (var layout in layouts)
        {
            var keys = layout.LettersByPhysicalKey.OrderBy(pair => pair.Key, StringComparer.Ordinal).ToList();
            faults.AddRange(keys
                .Where(pair => !catalogue.KnownInputs.Contains(pair.Key))
                .Select(pair => $"Layout '{layout.Name}': unknown physical key '{pair.Key}' writes '{pair.Value}'."));
            faults.AddRange(keys
                .GroupBy(pair => pair.Value, pair => pair.Key, StringComparer.Ordinal)
                .Where(letter => letter.Count() > 1)
                .Select(letter =>
                    $"Layout '{layout.Name}': letter '{letter.Key}' is on physical keys '{string.Join("' and '", letter)}'."));
        }

        return faults;
    }

    /// <exception cref="InvalidOperationException">The bindings have a fault; the message lists them all.</exception>
    public static void ThrowIfInvalid(
        ActionCatalogue catalogue,
        IReadOnlyList<InputBinding> bindings,
        IReadOnlyList<KeyboardLayout> layouts)
    {
        var faults = Validate(catalogue, bindings, layouts);
        if (faults.Count > 0)
        {
            throw new InvalidOperationException(
                "The input bindings are not valid:" + Environment.NewLine + string.Join(Environment.NewLine, faults));
        }
    }

    private static void CheckActionsHaveAnInput(
        ActionCatalogue catalogue, IReadOnlyList<InputBinding> bindings, List<string> faults)
    {
        foreach (var action in catalogue.Actions.Where(action => !action.HasButton))
        {
            if (!bindings.Any(binding => binding.Action == action.Id))
            {
                faults.Add($"Action '{action.Id}' has no binding and no button.");
            }
        }
    }

    // A binding with a fault is not checked further, so that one mistake is reported once.
    private static bool CheckReferences(ActionCatalogue catalogue, InputBinding binding, List<string> faults)
    {
        if (!catalogue.Actions.Any(action => action.Id == binding.Action))
        {
            faults.Add($"Input '{binding.Input}' in context '{binding.Context}' is bound to unknown action '{binding.Action}'.");
            return false;
        }

        if (!catalogue.Contexts.Any(context => context.Id == binding.Context))
        {
            faults.Add($"Action '{binding.Action}': unknown context '{binding.Context}' for input '{binding.Input}'.");
            return false;
        }

        if (!catalogue.KnownInputs.Contains(binding.Input))
        {
            faults.Add($"Action '{binding.Action}': unknown input '{binding.Input}' in context '{binding.Context}'.");
            return false;
        }

        return true;
    }

    private static string SymbolicIdentity(InputBinding binding) =>
        $"{binding.Basis}|{binding.Input}|{binding.Modifiers}|{binding.Gesture}";

    // In a layout, a letter is the physical key that writes it and a position is itself (rule 20).
    private static void CheckLayout(
        ActionCatalogue catalogue, List<InputBinding> usable, KeyboardLayout layout, List<string> faults)
    {
        var physicalOfLetter = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (physical, letter) in layout.LettersByPhysicalKey.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            physicalOfLetter.TryAdd(letter, physical);
        }

        var onLayout = new List<InputBinding>();
        foreach (var binding in usable)
        {
            if (binding.Basis == KeyBasis.Letter && !physicalOfLetter.ContainsKey(binding.Input))
            {
                faults.Add($"Action '{binding.Action}': letter '{binding.Input}' is not on layout '{layout.Name}'.");
                continue;
            }

            onLayout.Add(binding);
        }

        string PhysicalIdentity(InputBinding binding) =>
            $"{(binding.Basis == KeyBasis.Letter ? physicalOfLetter[binding.Input] : binding.Input)}"
            + $"|{binding.Modifiers}|{binding.Gesture}";

        ReportConflicts(catalogue, onLayout, PhysicalIdentity, mixedBasisOnly: true, $" on layout '{layout.Name}'", faults);
    }

    // Two actions of the same level in one profile with the same identity; the same action twice is no conflict.
    private static void ReportConflicts(
        ActionCatalogue catalogue,
        List<InputBinding> bindings,
        Func<InputBinding, string> identityOf,
        bool mixedBasisOnly,
        string where,
        List<string> faults)
    {
        var levelOf = catalogue.Contexts.ToDictionary(context => context.Id, context => context.Level);
        foreach (var profile in catalogue.Profiles)
        {
            var inProfile = bindings.Where(binding => profile.Contexts.Contains(binding.Context)).ToList();
            for (var first = 0; first < inProfile.Count; first++)
            {
                for (var second = first + 1; second < inProfile.Count; second++)
                {
                    var (a, b) = (inProfile[first], inProfile[second]);
                    if (a.Action != b.Action
                        && levelOf[a.Context] == levelOf[b.Context]
                        && identityOf(a) == identityOf(b)
                        && (!mixedBasisOnly || a.Basis != b.Basis))
                    {
                        faults.Add(
                            $"Actions '{a.Action}' ({a.Context}) and '{b.Action}' ({b.Context}) share input "
                            + $"'{a.Input}'{(a.Input == b.Input ? "" : $" and '{b.Input}'")} at level {levelOf[a.Context]}{where}.");
                    }
                }
            }
        }
    }
}
