namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// What a valley is made from (ADR-0009 D1). The seed text arrives already trimmed and NFC-normalised by the
/// entry layer (D7). The size is in metres because the sizes the game refuses need not be whole cells.
/// </summary>
public sealed record MapGenerationRequest(string NormalizedSeedText, int MapSizeM, MapGenerationData Data);
