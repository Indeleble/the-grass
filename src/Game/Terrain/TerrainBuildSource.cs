using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>What the view needs to build the ground: the map layout, the relief replica and the cells per region side.</summary>
public sealed record TerrainBuildSource(TerrainHeightLayout Layout, MirrorLayer<int> Relief, int RegionSizeCells)
{
    /// <summary>The substrate replica with its palette, to paint the ground; without it the ground stays white.</summary>
    public TerrainColourFeed? Colours { get; init; }

    /// <summary>The road field and how the roads look; without it the view keeps no road tiles.</summary>
    public TerrainRoadSource? Roads { get; init; }

    /// <summary>The replica of the grass (story 032); without it the view keeps no greenery textures.</summary>
    public GreeneryReplica? Greenery { get; init; }
}

/// <summary>What the road field of the ground needs, from data/game/terrain_view/ (story 023b).</summary>
/// <param name="TilesResidentMax">Most road tiles kept on the graphics card at once: the layers of the array.</param>
/// <param name="Field">The sizes of the field, which fix the samples of each tile.</param>
/// <param name="Look">How a road is painted; the shader of story 023b-2 reads it.</param>
public sealed record TerrainRoadSource(int TilesResidentMax, RoadFieldSettings Field, TerrainRoadLook Look);

/// <summary>How a drawn road looks (data/game/terrain_view/, story 023b-0).</summary>
public sealed record TerrainRoadLook(PaintColour BuiltColour, int EdgeWidthMm)
{
    public double InWorksFillOpacityFraction { get; init; }

    public double InWorksEdgeOpacityFraction { get; init; }

    public double EdgeShadeFraction { get; init; }

    public int EdgeNoiseMm { get; init; }

    public int NoiseWavelengthMm { get; init; }

    public double SurfaceVariationFraction { get; init; }
}
