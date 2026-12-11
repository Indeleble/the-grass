namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// The form of the valley of a cell, in the order of priority of rule 6. A scarp is part of its terrace for the
/// strata; it is kept apart because the noise and the drainage tell them apart.
/// </summary>
public enum ValleyForm : byte
{
    Channel,
    PondConnection,
    Pond,
    AbandonedMeander,
    Wadi,
    Outcrop,
    DryBed,
    Floodplain,
    Scarp,
    Terrace,
    Hillside,
    Plateau,
}
