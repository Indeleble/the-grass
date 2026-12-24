namespace TheGrass.Content;

/// <summary>How the texts of the terrain tool look, as the data file of the drawing tools says it.</summary>
public sealed record TrenchViewParameters(
    double WarningLiftM,
    double WarningPixelSizeRatio,
    int WarningFontSizePx,
    int WarningOutlinePx,
    int CursorOffsetPx,
    int CursorOutlinePx);
