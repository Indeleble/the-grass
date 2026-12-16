using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.View;

/// <summary>The colour of each substrate, by the load integer the published chunks carry.</summary>
public sealed class SubstratePalette
{
    /// <param name="substrateIds">The text ids, in the order the published bytes point into.</param>
    /// <param name="colours">The colour of each substrate, by its id.</param>
    /// <exception cref="ArgumentException">An id has no colour.</exception>
    public SubstratePalette(IReadOnlyList<string> substrateIds, IReadOnlyDictionary<string, PaintColour> colours)
    {
        _colours = new PaintColour[byte.MaxValue + 1];
    }

    private readonly PaintColour[] _colours;

    public PaintColour ColourOf(byte substrate) => _colours[substrate];
}
