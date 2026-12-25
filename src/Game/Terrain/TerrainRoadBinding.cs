using System;
using Godot;
using TheGrass.Content;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>
/// Gives the road field to the ground (story 023b-2): turns the data of the terrain view into the road source and sets
/// the parameters of the surface shader on the material of the ground.
/// </summary>
public static class TerrainRoadBinding
{
    // A universal unit conversion: the data is in millimetres, the shader works in metres.
    private const float MillimetresPerMetre = 1000f;

    private static readonly StringName SetShaderParameter = "set_shader_param";

    /// <summary>The road field and the look of the roads, from data/game/terrain_view/; the chunk is the map's.</summary>
    public static TerrainRoadSource SourceFrom(TerrainView view, TerrainHeightLayout layout)
    {
        ArgumentNullException.ThrowIfNull(view);
        var chunkSideMm = (int)Math.Round(layout.ChunkSideCells * (double)layout.CellSideMetres * MillimetresPerMetre);
        var colour = view.RoadBuiltColour;
        var look = new TerrainRoadLook(new PaintColour(colour.Red, colour.Green, colour.Blue), view.RoadEdgeWidthMm)
        {
            InWorksFillOpacityFraction = view.RoadInWorksFillOpacityFraction,
            InWorksEdgeOpacityFraction = view.RoadInWorksEdgeOpacityFraction,
            EdgeShadeFraction = view.RoadEdgeShadeFraction,
            EdgeNoiseMm = view.RoadEdgeNoiseMm,
            NoiseWavelengthMm = view.RoadNoiseWavelengthMm,
            SurfaceVariationFraction = view.RoadSurfaceVariationFraction,
        };

        return new TerrainRoadSource(
            view.RoadTilesResidentMax,
            new RoadFieldSettings(chunkSideMm, view.RoadFieldCellMm, view.RoadFieldMarginMm),
            look);
    }

    /// <summary>Sets on the material of the terrain the textures of the tiles, the sizes of the field and the look.</summary>
    public static void Bind(GodotObject material, RoadTileTextures textures, TerrainRoadSource roads)
    {
        ArgumentNullException.ThrowIfNull(material);
        ArgumentNullException.ThrowIfNull(textures);
        ArgumentNullException.ThrowIfNull(roads);
        var (field, look) = (roads.Field, roads.Look);
        var colour = look.BuiltColour;

        Set(material, "road_layers", textures.Layers);
        Set(material, "road_indirection", textures.Indirection);
        Set(material, "road_chunk_side_m", field.ChunkSideMm / MillimetresPerMetre);
        Set(material, "road_cell_m", field.CellMm / MillimetresPerMetre);
        Set(material, "road_margin_m", field.MarginMm / MillimetresPerMetre);
        Set(material, "road_built_colour", Color.Color8(colour.Red, colour.Green, colour.Blue));
        Set(material, "road_edge_width_m", look.EdgeWidthMm / MillimetresPerMetre);
        Set(material, "road_edge_shade_fraction", look.EdgeShadeFraction);
        Set(material, "road_in_works_fill_opacity_fraction", look.InWorksFillOpacityFraction);
        Set(material, "road_in_works_edge_opacity_fraction", look.InWorksEdgeOpacityFraction);
        Set(material, "road_edge_noise_m", look.EdgeNoiseMm / MillimetresPerMetre);
        Set(material, "road_noise_wavelength_m", look.NoiseWavelengthMm / MillimetresPerMetre);
        Set(material, "road_surface_variation_fraction", look.SurfaceVariationFraction);
    }

    private static void Set(GodotObject material, string parameter, Variant value) =>
        material.Call(SetShaderParameter, parameter, value);
}
