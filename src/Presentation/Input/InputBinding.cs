using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Input;

/// <summary>The modifiers that take part in the identity of a binding; Alt is a state, not a modifier.</summary>
[Flags]
public enum KeyModifiers
{
    None = 0,
    Ctrl = 1,
    Shift = 2,
}

/// <summary>What the player does with an input.</summary>
public enum InputGesture
{
    Press,
    Hold,
    Click,
    Drag,
    DoubleClick,
    Wheel,
}

/// <summary>How a key is named: by its physical place on the keyboard, or by the letter on it (rule 20).</summary>
public enum KeyBasis
{
    Position,
    Letter,
}

/// <summary>One assignment of an input to an action in a context. Its identity is input, modifiers and gesture.</summary>
public readonly record struct InputBinding(
    string Action,
    string Context,
    string Input,
    KeyBasis Basis = KeyBasis.Position,
    KeyModifiers Modifiers = KeyModifiers.None,
    InputGesture Gesture = InputGesture.Press);

/// <summary>The letter that each physical key writes in a keyboard layout.</summary>
public sealed record KeyboardLayout(string Name, IReadOnlyDictionary<string, string> LettersByPhysicalKey);
