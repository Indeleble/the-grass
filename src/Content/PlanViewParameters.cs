namespace TheGrass.Content;

/// <summary>How the plan of the drawing tools and the mark of the orbit look, as their data file says it.</summary>
public sealed record PlanViewParameters(
    TerrainColour UnknownColour,
    TerrainColour BuildableColour,
    TerrainColour AdjustedColour,
    TerrainColour NotBuildableColour,
    TerrainColour ChangingColour,
    double PlanOpacity,
    double BorderShade,
    double PatternShade,
    double PatternTileM,
    double GhostBorderOpacity,
    double PendingOpacityFactor,
    double LabelLiftM,
    double LabelPixelSizeM,
    int LabelFontSizePx,
    int LabelOutlinePx,
    TerrainColour OrbitMarkColour,
    double OrbitMarkOpacity,
    double OrbitMarkRadiusPx,
    double OrbitMarkThicknessRatio);
