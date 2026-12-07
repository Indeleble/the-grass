using System;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>The parameters of the player's texts, which the presentation reads.</summary>
/// <param name="GrowthMarginPct">How much longer than English a text may be for every screen to still hold it.</param>
public sealed record TextParameters(int GrowthMarginPct) : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteInteger(GrowthMarginPct);
    }
}

/// <summary>How the parameters of the player's texts are loaded from data/.</summary>
public static class TextBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "text";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "game/text/text.jsonc";

    private const string GrowthMargin = "text_growth_margin_pct";

    public static ParameterBinding Parameters =>
        ParameterBinding.Of(Name, DataPath, new SchemaMigrations(1), (root, _) => new TextParameters(
            // The schema has bounded it; an integer may still be written as '40.0', which only decimal reads.
            (int)root.Value[GrowthMargin]!.GetValue<decimal>()));
}
