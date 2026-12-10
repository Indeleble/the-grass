namespace TheGrass.Simulation.World.Terrain;

/// <summary>A typed handle of a dense row-major layer, so the element type is checked at compile time
/// (ADR-0008, interfaces).</summary>
public readonly struct DenseLayer<T>
    where T : unmanaged
{
    internal DenseLayer(DenseLayerId id) => Id = id;

    internal DenseLayerId Id { get; }
}

// Zero is left unused, so that default(DenseLayer<T>) names no layer.
internal enum DenseLayerId : byte
{
    Surface = 1,
    TopLayerSubstrate,
    BottomSubstrate,
    BottomTop,
    Occupancy,
}
