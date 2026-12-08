namespace TheGrass.Simulation.Geometry;

/// <summary>
/// The cells of one row from <paramref name="FirstX"/> to <paramref name="LastX"/>, both included. It is the
/// shape in which a zone command carries its cells (ADR-0003 D6, ADR-0016 D5).
/// </summary>
public readonly record struct CellRowRun(int Row, int FirstX, int LastX);
