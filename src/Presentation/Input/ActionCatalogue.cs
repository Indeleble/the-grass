using System.Collections.Generic;

namespace TheGrass.Presentation.Input;

/// <summary>An action of the player; one with a button on screen needs no key.</summary>
public readonly record struct ActionDefinition(string Id, bool HasButton = false);

/// <summary>A set of actions that are active together, at one of the levels of rule 15.</summary>
public readonly record struct InputContext(string Id, int Level)
{
    /// <summary>The level of a text field, a modal dialog or a game screen: nothing below it acts while it is open.</summary>
    public const int ExclusiveLevel = 6;
}

/// <summary>The contexts that are active together at one time, such as a tool and its sub-tool.</summary>
public sealed record InputProfile(string Id, IReadOnlyList<string> Contexts);

/// <summary>Everything the bindings are checked against: actions, contexts, profiles and the inputs that exist.</summary>
public sealed record ActionCatalogue(
    IReadOnlyList<ActionDefinition> Actions,
    IReadOnlyList<InputContext> Contexts,
    IReadOnlyList<InputProfile> Profiles,
    IReadOnlySet<string> KnownInputs);
