namespace TheGrass.Simulation.Publication;

/// <summary>The highest water surface of one wet chunk; a chunk without a row is dry.</summary>
/// <param name="ChunkIndex">The chunk of the grid.</param>
/// <param name="MaxSurfaceUnits">The elevation of that surface, in 0.1 mm (ADR-0008 D2).</param>
public readonly record struct ChunkWaterCeilingRow(int ChunkIndex, int MaxSurfaceUnits);
