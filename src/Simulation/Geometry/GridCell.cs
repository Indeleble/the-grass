namespace TheGrass.Simulation.Geometry;

/// <summary>A cell of the terrain grid: column along X and row along Z.</summary>
public readonly record struct GridCell(int X, int Z);
