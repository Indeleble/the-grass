namespace TheGrass.Simulation.World.Terrain;

/// <summary>One stratum laid over the original material of a cell (ADR-0008 D3).</summary>
public readonly record struct FillStratumRow(CellIndex Cell, byte Substrate, int Thickness, bool HasSoil);
