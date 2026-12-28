using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The numbers of the core of the water, already computed in double, as the twin reads them and a GPU solver
/// uploads them (hidrología 042, D39). Keeping them in one place is what keeps both solvers on the same sums.
/// </summary>
public sealed class WaterKernelCoefficients
{
    // Acceleration of gravity, m/s²: a physical constant, not a design value.
    public const double Gravity = 9.81;

    public const double CellSideMetres = GridResolve.CellSizeMm / 1000.0;

    // 0.1 L in m³: the unit of water (ADR-0001 D4).
    public const double UnitsPerCubicMetre = 10_000;

    public const double UnitDepthMetres = 1 / (CellSideMetres * CellSideMetres * UnitsPerCubicMetre);

    // Each of the four faces of a cell may take at most a quarter of its water, so no cell goes below zero.
    public const int DonorShare = 4;

    // One unit in the fixed point of the remainder of a face: an internal technical scale (D20).
    public const int RemainderScale = 1 << 30;

    // Above this, the cube root is taken of an eighth, which keeps it inside the domain of DetMath.Log.
    public const double CubeRootLimit = 8;

    // Water units of depth in one unit of elevation (0.1 mm): 0.1 L over a cell is 0.025 mm of sheet.
    public const long UnitsPerElevationUnit = (long)GridResolve.CellSizeMm * GridResolve.CellSizeMm / 1_000_000;

    // The θ diffusion counts a neighbour face whole when the deeper of the two sheets is at most this many times the
    // other (story 059): a river that turns at every cell is not mixed with the still water of its banks. A
    // technical value of the scheme, not of design.
    public const int AlikeSheetRatio = 2;

    // What a shallower neighbour counts beyond that ratio. With nothing at all, no wall or lip stops the slosh of a
    // full basin, which leaves over the lip; with 0.3, a winding river runs a tenth deeper than a straight one. A
    // deeper neighbour counts nothing: it would push its water up the bank. A power of two, exact in float.
    public const double ShallowerSheetWeight = 0.125;

    // The θ diffusion reads the old flow of the face before, one cell beyond the one water can cross in a
    // substep, and that flow may be left from before the refresh: two cells even with a period of one (D103).
    public const int MinActivationReachCells = 2;

    public WaterKernelCoefficients(WaterSolverParameters parameters, int substeps)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(substeps);

        ActivationReachCells = Math.Max(parameters.ActivationPeriodSubsteps, MinActivationReachCells);
        SubstepSeconds = (double)parameters.StepSeconds / substeps;
        Theta = ToDouble(parameters.DiffusionTheta);
        MinFlowDepthMetres = ToDouble(parameters.MinFlowDepthMetres);

        var roughness = ToDouble(parameters.ManningRoughness);
        FrictionFactor = Gravity * SubstepSeconds * roughness * roughness;
        FilmUnits = LargestFilm();
    }

    /// <summary>
    /// How far, in rows plus columns, the water of a cell may reach before the next activation: water crosses at
    /// most one face per substep (D103).
    /// </summary>
    public int ActivationReachCells { get; }

    /// <summary>Seconds of one substep (Δt).</summary>
    public double SubstepSeconds { get; }

    /// <summary>Weight of the old flow of the face against that of its neighbours (θ).</summary>
    public double Theta { get; }

    /// <summary>g · Δt · n², the factor of the friction term.</summary>
    public double FrictionFactor { get; }

    /// <summary>A face with a sheet no deeper than this carries no flow (lamina_minima).</summary>
    public double MinFlowDepthMetres { get; }

    /// <summary>The most water a cell can hold and still be a film, in units.</summary>
    public int FilmUnits { get; }

    /// <summary>Whether a sheet of this depth over a face carries no flow.</summary>
    public bool IsFilm(double depthMetres) => depthMetres <= MinFlowDepthMetres;

    internal static double ToDouble(Ratio value) => (double)value.Numerator / value.Denominator;

    // The same comparison as the face, so that the threshold follows lamina_minima to the last unit.
    private int LargestFilm()
    {
        var units = DetMath.ToInt64Checked(MinFlowDepthMetres / UnitDepthMetres);
        while (units > 0 && !IsFilm(units * UnitDepthMetres))
        {
            units--;
        }

        while (IsFilm((units + 1) * UnitDepthMetres))
        {
            units++;
        }

        return (int)Math.Min(units, int.MaxValue);
    }
}
