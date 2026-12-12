namespace TheGrass.Simulation.World.Terrain;

/// <summary>
/// A signed absolute level in units of 0.1 mm (ADR-0008 D2): one unit over a cell of 2 m is 400 cm3.
/// </summary>
public readonly record struct Elevation(int Units)
{
    public const int UnitsPerMetre = 10_000;
}
