using System;
using System.Text;

namespace TheGrass.Presentation.Input;

/// <summary>
/// Turns the typed seed into the text the simulation hashes and the save carries (ADR-0009 D7). Case and inner
/// spaces are kept: they give a different valley.
/// </summary>
public static class SeedText
{
    /// <exception cref="ArgumentException">Nothing is left after trimming, or the text is not valid UTF-16.</exception>
    public static string Normalise(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        return text.Trim().Normalize(NormalizationForm.FormC);
    }
}
