using System;
using System.Collections.Generic;
using TheGrass.Content;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Valley;

/// <summary>Turns the substrate colours of data/ into the palette of the drawn terrain: Content does not reference it.</summary>
public static class SubstratePaletteConversion
{
    /// <param name="view">The terrain view parameters of data/game/terrain_view.</param>
    /// <param name="substrateIds">The ids of the game, in the order the published substrate bytes point into.</param>
    public static SubstratePalette PaletteOf(TerrainView view, IReadOnlyList<string> substrateIds)
    {
        ArgumentNullException.ThrowIfNull(view);
        var colours = new Dictionary<string, PaintColour>(view.SubstrateColours.Count);
        foreach (var (id, colour) in view.SubstrateColours)
        {
            colours[id] = new PaintColour(colour.Red, colour.Green, colour.Blue);
        }

        return new SubstratePalette(substrateIds, colours);
    }
}
