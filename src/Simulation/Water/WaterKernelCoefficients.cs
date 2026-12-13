using System;

namespace TheGrass.Simulation.Water;

/// <summary>The numbers of the core of the water, already computed, as the twin and the GPU read them.</summary>
public sealed class WaterKernelCoefficients
{
    public WaterKernelCoefficients(WaterSolverParameters parameters, int substeps) =>
        throw new NotImplementedException();

    public static double Gravity => throw new NotImplementedException();

    public static double CellSideMetres => throw new NotImplementedException();

    public static double UnitsPerCubicMetre => throw new NotImplementedException();

    public static double UnitDepthMetres => throw new NotImplementedException();

    public static int DonorShare => throw new NotImplementedException();

    public static int RemainderScale => throw new NotImplementedException();

    public static double CubeRootLimit => throw new NotImplementedException();

    public static long UnitsPerElevationUnit => throw new NotImplementedException();

    public double SubstepSeconds => throw new NotImplementedException();

    public double Theta => throw new NotImplementedException();

    public double FrictionFactor => throw new NotImplementedException();

    public double MinFlowDepthMetres => throw new NotImplementedException();

    public int FilmUnits => throw new NotImplementedException();
}
