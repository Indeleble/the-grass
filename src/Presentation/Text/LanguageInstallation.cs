namespace TheGrass.Presentation.Text;

/// <summary>
/// An installed language with validated metadata and the layer that first brought it:
/// 0 is the base game, mods follow in load order.
/// </summary>
public sealed record LanguageInstallation(LanguageMetadata Metadata, int LoadOrder);
