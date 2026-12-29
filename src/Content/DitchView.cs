namespace TheGrass.Content;

/// <summary>How an irrigation ditch is drawn.</summary>
/// <param name="FieldCellMm">The distance between two samples of the field of the ditches.</param>
/// <param name="FieldMarginMm">How far from the drawn edge the field keeps its distance.</param>
/// <param name="BankSlopeRatio">How much the bank rises for each unit it runs.</param>
/// <param name="ToeInsetMm">How far inside the drawn edge the bank starts.</param>
/// <param name="RayStepsMax">Most steps one pixel takes down to the bank or the bottom.</param>
/// <param name="RayAdvanceMaxMm">Most one such step advances.</param>
/// <param name="TilesPerFrameMax">Most tiles of the field one frame uploads.</param>
/// <param name="TilesResidentMax">Most tiles of the field kept on the graphics card at once.</param>
public sealed record DitchView(
    int FieldCellMm,
    int FieldMarginMm,
    double BankSlopeRatio,
    int ToeInsetMm,
    int RayStepsMax,
    int RayAdvanceMaxMm,
    int TilesPerFrameMax,
    int TilesResidentMax);
