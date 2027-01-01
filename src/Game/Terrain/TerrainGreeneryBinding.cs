using System;
using Godot;
using TheGrass.Game.Valley;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>Sets the grass parameters of the surface shader on the material of the ground (story 032b).</summary>
public static class TerrainGreeneryBinding
{
    private static readonly StringName SetShaderParameter = "set_shader_param";

    /// <param name="material">The material of the terrain.</param>
    /// <param name="textures">The green and dry cover of the cells.</param>
    /// <param name="regions">The regions of the drawn grid, in each direction: one layer of the textures for each.</param>
    /// <param name="look">The colours and the strength by cover, from data/.</param>
    public static void Bind(GodotObject material, GreeneryTextures textures, Vector2I regions, TerrainGreeneryLook look)
    {
        ArgumentNullException.ThrowIfNull(material);
        ArgumentNullException.ThrowIfNull(textures);
        ArgumentNullException.ThrowIfNull(look);

        Set(material, "grass_layers", textures.Layers);
        Set(material, "grass_regions", regions);
        Set(material, "grass_strength", look.StrengthByCover);
        Set(material, "grass_green_colour", ColourOf(look.Green));
        Set(material, "grass_parched_colour", ColourOf(look.Parched));
    }

    private static Color ColourOf(PaintColour colour) => Color.Color8(colour.Red, colour.Green, colour.Blue);

    private static void Set(GodotObject material, string parameter, Variant value) =>
        material.Call(SetShaderParameter, parameter, value);
}
