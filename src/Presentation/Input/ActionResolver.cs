using System;
using System.Collections.Generic;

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
    public ActionResolver(
        ActionCatalogue catalogue, IReadOnlyList<InputBinding> bindings, IReadOnlySet<string> movementKeys)
    {
    }

    /// <returns>False if no action takes the press.</returns>
    public bool TryResolve(
        InputProfile profile, KeyPress press, InputGesture gesture, IActionConditions conditions, out string action) =>
        throw new NotImplementedException();
}
