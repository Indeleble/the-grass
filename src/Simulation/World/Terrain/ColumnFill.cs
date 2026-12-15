namespace TheGrass.Simulation.World.Terrain;

/// <summary>One fill of a published column, as the view needs it to cost a path through the ground (TR-trazado-010).</summary>
public readonly record struct ColumnFill(byte Substrate, bool HasSoil, int Thickness);
