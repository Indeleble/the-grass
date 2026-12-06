namespace TheGrass.Content.Locale;

/// <summary>One source of texts: the base game or a mod, already placed in load order by the mod loader (ADR-0021 D5).</summary>
/// <param name="Origin">The base game or 'mod:&lt;id&gt;'; copied to every entry for diagnostics.</param>
/// <param name="Folder">The 'data/locale' folder of the origin: one subfolder per language.</param>
public sealed record LocaleLayer(string Origin, string Folder);
