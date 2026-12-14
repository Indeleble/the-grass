namespace TheGrass.Simulation.Water;

/// <summary>
/// The cube root of the sheet over a face, by its depth in whole water units (D90, montaje 018). The depth of a face
/// is always a whole number of units, so each root is the same bits as <see cref="SurfaceFlux.CubeRoot"/>; it is
/// computed once per depth instead of once per face and substep, where it was the dearest sum of the face.
/// </summary>
/// <remarks>
/// Several partitions may fill the same entry at once: each writes the same bits, and a write of a double is
/// atomic, so a reader sees either nothing yet (and computes it) or the root.
/// </remarks>
internal sealed class DepthCubeRoots
{
    // A technical size, not a design value: 6.5 m of sheet in 2 MB. Deeper sheets are rare and computed each time.
    private const int Capacity = 1 << 18;

    private readonly double[] _roots = new double[Capacity];

    public double Of(long depthUnits)
    {
        if ((ulong)depthUnits >= Capacity)
        {
            return Root(depthUnits);
        }

        // No root of a positive depth is zero, so zero marks an entry not yet computed.
        var root = _roots[depthUnits];
        if (root == 0)
        {
            root = Root(depthUnits);
            _roots[depthUnits] = root;
        }

        return root;
    }

    private static double Root(long depthUnits) =>
        SurfaceFlux.CubeRoot(depthUnits * WaterKernelCoefficients.UnitDepthMetres);
}
