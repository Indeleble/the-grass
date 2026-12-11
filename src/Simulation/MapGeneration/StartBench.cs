namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// The flat of the start (rule 3): a piece, which neither the noise nor the finishing touches. Its surface is that
/// of the terrace it lies in, which already falls to the scarp by the drainage slope.
/// </summary>
internal sealed record StartBench(MapPoint Centre, double RadiusM)
{
    // One unit of height is 0.1 mm (ADR-0008 D2).
    private const double UnitsPerMetre = 10_000;

    public bool Covers(MapPoint point) => Centre.DistanceTo(point) <= RadiusM;

    /// <summary>F3: the lowest point of the flat is the margin or more over the bed of the channel.</summary>
    public static bool IsDry(int lowestBenchUnits, int channelBedUnits, double marginM) =>
        lowestBenchUnits - channelBedUnits >= marginM * UnitsPerMetre;
}
