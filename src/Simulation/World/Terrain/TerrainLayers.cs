namespace TheGrass.Simulation.World.Terrain;

/// <summary>The dense layers of the grid that can be read by chunk (ADR-0008 D9).</summary>
public static class TerrainLayers
{
    public static DenseLayer<int> Surface { get; } = new(DenseLayerId.Surface);

    /// <summary>The load-time integer of the substrate, never to be saved.</summary>
    public static DenseLayer<byte> TopLayerSubstrate { get; } = new(DenseLayerId.TopLayerSubstrate);

    /// <summary>The load-time integer of the substrate, never to be saved.</summary>
    public static DenseLayer<byte> BottomSubstrate { get; } = new(DenseLayerId.BottomSubstrate);

    public static DenseLayer<int> BottomTop { get; } = new(DenseLayerId.BottomTop);

    public static DenseLayer<byte> Occupancy { get; } = new(DenseLayerId.Occupancy);
}
