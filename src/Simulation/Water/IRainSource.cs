namespace TheGrass.Simulation.Water;

/// <summary>
/// The rain of one step of a storm (ADR-0023 D7). <paramref name="TotalDepth"/> is the depth of the whole storm in
/// water units per cell; the two fractions are those fallen before and after the step, in Q16.
/// </summary>
public readonly record struct StormStep(
    long TotalDepth, int CumulativeBeforeQ16, int CumulativeAfterQ16, bool IsFirstStep);

public interface IRainSource
{
    /// <summary>
    /// A pure function of the climate state and the step. False outside a storm of the current day.
    /// </summary>
    bool TryGetStormStep(long worldStep, out StormStep storm);
}
