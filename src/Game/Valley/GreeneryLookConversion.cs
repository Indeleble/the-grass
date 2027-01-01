using System;
using System.Collections.Generic;
using TheGrass.Content;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Valley;

/// <summary>What the surface shader reads to paint the grass.</summary>
/// <param name="Green">The colour of green grass.</param>
/// <param name="Parched">The colour of parched grass.</param>
/// <param name="StrengthByCover">How strong the colour is for each published byte of cover, from 0 (bare) to 255.</param>
public sealed record TerrainGreeneryLook(PaintColour Green, PaintColour Parched, float[] StrengthByCover);

/// <summary>Turns the look of the grass of data/ into the table the shader reads.</summary>
public static class GreeneryLookConversion
{
    // One entry for each value of the published byte of cover.
    private const int TableSize = byte.MaxValue + 1;

    /// <param name="view">The look of the grass, from data/game/terrain_view.</param>
    public static TerrainGreeneryLook LookOf(GrassView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        var strengths = new float[TableSize];
        // Entry 0 stays bare whatever the curve says.
        for (var cover = 1; cover < TableSize; cover++)
        {
            strengths[cover] = (float)StrengthAt(view.StrengthCurve, cover / (double)byte.MaxValue);
        }

        return new TerrainGreeneryLook(ColourOf(view.GreenColour), ColourOf(view.ParchedColour), strengths);
    }

    // Linear between the points, which the loader keeps in increasing h; past either end, that of the end.
    private static double StrengthAt(IReadOnlyList<GrassStrengthPoint> curve, double cover)
    {
        var last = curve.Count - 1;
        if (cover >= curve[last].HFraction)
        {
            return curve[last].StrengthFraction;
        }

        var upper = 0;
        while (cover > curve[upper].HFraction)
        {
            upper++;
        }

        if (upper == 0)
        {
            return curve[0].StrengthFraction;
        }

        var (from, to) = (curve[upper - 1], curve[upper]);
        var along = (cover - from.HFraction) / (to.HFraction - from.HFraction);
        return from.StrengthFraction + (along * (to.StrengthFraction - from.StrengthFraction));
    }

    private static PaintColour ColourOf(TerrainColour colour) => new(colour.Red, colour.Green, colour.Blue);
}
