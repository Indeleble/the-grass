using System;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>The parameters of the player's texts, which the presentation reads.</summary>
/// <param name="GrowthMarginPct">How much longer than English a text may be for every screen to still hold it.</param>
public sealed record TextParameters(int GrowthMarginPct) : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer) => throw new NotImplementedException();
}

/// <summary>How the parameters of the player's texts are loaded from data/.</summary>
public static class TextBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "text";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "game/text/text.jsonc";

    public static ParameterBinding Parameters => throw new NotImplementedException();
}
