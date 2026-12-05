namespace TheGrass.Simulation.Geometry;

/// <summary>A horizontal position in whole millimetres from the (0, 0) corner of the map (ADR-0016 D2).</summary>
public readonly record struct Mm2(int X, int Z);
