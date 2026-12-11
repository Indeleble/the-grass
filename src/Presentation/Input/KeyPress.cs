namespace TheGrass.Presentation.Input;

/// <summary>
/// A key event as the engine adapter reports it: the physical place of the key, the letter it writes in the player's
/// layout, and the modifiers held. Alt is not a modifier (rule 15).
/// </summary>
public readonly record struct KeyPress(string PhysicalKey, string Letter, KeyModifiers Modifiers = KeyModifiers.None);
