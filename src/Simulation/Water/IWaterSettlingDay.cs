namespace TheGrass.Simulation.Water;

/// <summary>A valley that is settling, one whole game day at a time (hydrology rule 16).</summary>
internal interface IWaterSettlingDay
{
    /// <summary>
    /// Runs one game day, with its daily step, and gives the water left at its close: surface and soil together,
    /// in units of 0.1 L.
    /// </summary>
    long SimulateDay();
}
