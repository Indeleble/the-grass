namespace TheGrass.Simulation.World.Terrain;

/// <summary>How much an obstacle lifts the effective elevation of its cell (ADR-0008 D6).</summary>
public readonly record struct ObstacleRiseRow(CellIndex Cell, int Rise);
