namespace TheGrass.Simulation.World.Terrain;

/// <summary>The groups of layers that a chunk versions apart, so that only what changed is copied
/// (ADR-0008 D7).</summary>
public enum TerrainLayerGroup : byte
{
    Relief,
    Column,
    Occupancy,
    Faces,
}
