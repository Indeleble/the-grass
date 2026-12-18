using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>What the view needs to build the ground: the map layout, the relief replica and the cells per region side.</summary>
public sealed record TerrainBuildSource(TerrainHeightLayout Layout, MirrorLayer<int> Relief, int RegionSizeCells)
{
    private TerrainColourFeed? _none;

    public TerrainColourFeed? Colours
    {
        get => _none;
        init => _none = null;
    }
}
