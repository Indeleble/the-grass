using System;

namespace TheGrass.Presentation.Text;

/// <summary>Generates the test pseudo-language from the English patterns.</summary>
public sealed class PseudoLanguage
{
    public PseudoLanguage(int textGrowthMarginPct)
    {
    }

#pragma warning disable CA1822 // Signature only: the implementation reads the margin.
    public string Translate(string pattern) => throw new NotImplementedException();
#pragma warning restore CA1822
}
