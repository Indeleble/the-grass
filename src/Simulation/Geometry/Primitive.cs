namespace TheGrass.Simulation.Geometry;

/// <summary>The line or circular arc between two consecutive points of a stroke (ADR-0016 D3).</summary>
/// <param name="SagittaMm">
/// From the middle of the chord to the middle of the arc, positive to the left of the way, with east +X and
/// south +Z. Zero, the default, is a line.
/// </param>
public readonly record struct Primitive(int SagittaMm);
