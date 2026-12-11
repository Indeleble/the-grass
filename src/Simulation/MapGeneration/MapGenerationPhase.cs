namespace TheGrass.Simulation.MapGeneration;

/// <summary>The states of a generation, in the order of the specification ("Estados y transiciones").</summary>
public enum MapGenerationPhase
{
    NotStarted,
    Skeleton,
    Relief,
    Finishing,
    StrataAndVegetation,
    SettlingWater,
    Ready,
    Cancelled,
}
