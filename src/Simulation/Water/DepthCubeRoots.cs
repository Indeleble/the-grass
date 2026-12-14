using System;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The cube root of the sheet over a face, by its depth in whole water units (D90, montaje 018). The depth of a face
/// is always a whole number of units, so each root is the same bits as <see cref="SurfaceFlux.CubeRoot"/>.
/// </summary>
internal sealed class DepthCubeRoots
{
    public double Of(long depthUnits) => throw new NotImplementedException();
}
