namespace TheGrass.Presentation.Text;

/// <summary>One row of the language selector: the code and the name to paint, already told apart from its namesakes.</summary>
public sealed record LanguageOption(LanguageCode Code, string Name);
