namespace TheGrass.Simulation.Water;

/// <summary>Water that left the sheet and the soil, in units f.</summary>
/// <param name="Evaporated">From the sheet and from the soil.</param>
/// <param name="Percolated">Towards the aquifer.</param>
internal readonly record struct SoilLosses(long Evaporated, long Percolated);
