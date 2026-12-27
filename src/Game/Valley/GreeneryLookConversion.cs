using System;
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
    /// <param name="view">The look of the grass, from data/game/terrain_view.</param>
    public static TerrainGreeneryLook LookOf(GrassView view) => new(default, default, new float[256]);
}
