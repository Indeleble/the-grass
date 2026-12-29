using TheGrass.Content;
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

    /// <summary>How what has been dug is drawn; without it the view keeps no tiles of it.</summary>
    public TerrainDugSource? Dug { get; init; }

    /// <summary>How the irrigation ditches are drawn; without it the view keeps no tiles of them.</summary>
    public TerrainDitchSource? Ditches { get; init; }
}

/// <summary>What the ground needs to draw what has been dug, from data/game/terrain_view/ (suavizado 006).</summary>
/// <param name="TilesResidentMax">Most tiles kept on the graphics card at once: the layers of the array.</param>
/// <param name="Field">The sizes of the field, the same the <see cref="DugField"/> is made with.</param>
/// <param name="RayStepsMax">Most steps one pixel takes down to the bank or the bottom.</param>
/// <param name="Colour">The colour of the bank and of the bottom.</param>
public sealed record TerrainDugSource(
    int TilesResidentMax, DugFieldSettings Field, int RayStepsMax, PaintColour Colour)
{
    public static TerrainDugSource From(DugView view)
    {
        System.ArgumentNullException.ThrowIfNull(view);
        var colour = view.GroundColour;
        return new TerrainDugSource(
            view.TilesResidentMax,
            new DugFieldSettings(view.FieldCellMm, view.FieldMarginMm, view.BankSlopeRatio, view.ToeInsetMm),
            view.RayStepsMax,
            new PaintColour(colour.Red, colour.Green, colour.Blue));
    }
}

/// <summary>What the ground needs to draw the irrigation ditches, from data/game/terrain_view/ (story obras-hidraulicas 017d).</summary>
/// <param name="TilesResidentMax">Most tiles kept on the graphics card at once: the layers of the array.</param>
/// <param name="Field">The sizes of the field, the same the <see cref="DitchField"/> is made with.</param>
/// <param name="RayStepsMax">Most steps one pixel takes down to the bank or the bottom.</param>
/// <param name="RayAdvanceMaxMm">Most one such step advances.</param>
public sealed record TerrainDitchSource(int TilesResidentMax, DugFieldSettings Field, int RayStepsMax, int RayAdvanceMaxMm)
{
    public static TerrainDitchSource From(DitchView view)
    {
        System.ArgumentNullException.ThrowIfNull(view);
        return new TerrainDitchSource(
            view.TilesResidentMax,
            new DugFieldSettings(view.FieldCellMm, view.FieldMarginMm, view.BankSlopeRatio, view.ToeInsetMm),
            view.RayStepsMax,
            view.RayAdvanceMaxMm);
    }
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
