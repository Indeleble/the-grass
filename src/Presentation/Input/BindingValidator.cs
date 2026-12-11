using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Input;

/// <summary>Checks the base bindings when the game starts (camera and controls, rules 16 and 20).</summary>
public static class BindingValidator
{
    /// <returns>One message per fault, each naming the action and the input; empty if the bindings are valid.</returns>
    public static IReadOnlyList<string> Validate(
        ActionCatalogue catalogue,
        IReadOnlyList<InputBinding> bindings,
        IReadOnlyList<KeyboardLayout> layouts) => throw new NotImplementedException();

    /// <exception cref="InvalidOperationException">The bindings have a fault; the message lists them all.</exception>
    public static void ThrowIfInvalid(
        ActionCatalogue catalogue,
        IReadOnlyList<InputBinding> bindings,
        IReadOnlyList<KeyboardLayout> layouts) => throw new NotImplementedException();
}
