namespace TheGrass.Simulation.Publication;

/// <summary>A turning point of the path a settler walks in a step (ADR-0010 D7).</summary>
/// <param name="X">Millimetres from the corner (0, 0) of the map.</param>
/// <param name="Z">Millimetres from the corner (0, 0) of the map.</param>
/// <param name="InstantMs">World milliseconds since the start of the step at which the settler is there.</param>
public readonly record struct PathVertex(int X, int Z, int InstantMs)
{
    // Technical size, not balance: it bounds what one step copies per settler (ADR-0010 D7).
    public const int MaxPerPath = 16;
}
