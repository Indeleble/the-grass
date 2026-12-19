using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>What the view needs to build the ground: the map layout, the relief replica and the cells per region side.</summary>
public sealed record TerrainBuildSource(TerrainHeightLayout Layout, MirrorLayer<int> Relief, int RegionSizeCells)
{
    /// <summary>The substrate replica with its palette, to paint the ground; without it the ground keeps its plain colour.</summary>
    public TerrainColourFeed? Colours { get; init; }
}
