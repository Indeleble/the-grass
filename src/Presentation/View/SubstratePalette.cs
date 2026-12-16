using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.View;

/// <summary>The colour of each substrate, by the load integer the published chunks carry.</summary>
public sealed class SubstratePalette
{
    private readonly PaintColour[] _colours;

    /// <param name="substrateIds">The text ids, in the order the published bytes point into.</param>
    /// <param name="colours">The colour of each substrate, by its id.</param>
    /// <exception cref="ArgumentException">An id has no colour.</exception>
    public SubstratePalette(IReadOnlyList<string> substrateIds, IReadOnlyDictionary<string, PaintColour> colours)
    {
        ArgumentNullException.ThrowIfNull(substrateIds);
        ArgumentNullException.ThrowIfNull(colours);
        _colours = new PaintColour[substrateIds.Count];
        for (var substrate = 0; substrate < _colours.Length; substrate++)
        {
            var id = substrateIds[substrate];
            _colours[substrate] = colours.TryGetValue(id, out var colour)
                ? colour
                : throw new ArgumentException($"The substrate '{id}' has no colour.", nameof(colours));
        }
    }

    public PaintColour ColourOf(byte substrate) => _colours[substrate];
}
