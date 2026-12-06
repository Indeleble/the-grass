namespace TheGrass.Presentation.Text;

/// <summary>
/// One translated entry handed over by the game layer (a plain copy of the content layer's entry,
/// because Presentation never references Content, ADR-0027 D7).
/// </summary>
public sealed record TextEntry(string Key, string Text, string Origin, string File, int Line);
