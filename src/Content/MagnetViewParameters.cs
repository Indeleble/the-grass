namespace TheGrass.Content;

/// <summary>How the mark of the magnet looks, as the data file of the drawing tools says it.</summary>
public sealed record MagnetViewParameters(
    TerrainColour RingColour,
    double RingOpacity,
    double RingWidthRatio,
    TerrainColour IconColour,
    TerrainColour RefusedIconColour,
    double IconLiftM,
    double IconSideM,
    double LabelPixelSizeM,
    int LabelFontSizePx,
    int LabelOutlinePx,
    int LabelOffsetPx);
