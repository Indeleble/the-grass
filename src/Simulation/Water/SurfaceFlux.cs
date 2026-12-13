using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Water;

/// <summary>
/// One side of a face. The surface and the bed are in water units of depth over the datum, so that they are
/// whole numbers and still water has exactly no slope.
/// </summary>
internal readonly record struct FaceSide(long Surface, long Bed, int Water);

/// <summary>What a face carries from one substep to the next, and the mean old flow of its two neighbours.</summary>
internal readonly record struct FaceMemory(double Flow, double NeighbourFlow, int Remainder);

/// <summary>The new flow of a face (m²/s), the whole units it moves and what is left for the next substep.</summary>
internal readonly record struct FaceMove(double Flow, int Units, int Remainder);

/// <summary>
/// The whole units a face moves in a substep and the fraction of a unit it keeps for the next one, in units of
/// 2⁻³⁰ (D20). The carry is done on integers, so the remainder never goes through floating point and the GPU
/// can do the same sum in float32 (hidrología 043, D40).
/// </summary>
internal static class FaceCarry
{
    // One unit in fixed point: an internal technical scale (D20).
    private const int Scale = 1 << 30;

    /// <summary>
    /// Splits <paramref name="movement"/> (units, rounded towards zero) plus <paramref name="remainder"/> into
    /// whole units and the new remainder; above the donor <paramref name="cap"/> it moves the cap and keeps no
    /// remainder.
    /// </summary>
    public static (int Units, int Remainder) Apply(double movement, int remainder, int cap)
    {
        var whole = ToInt32(movement);

        // movement − whole is exact and below one, and scaling by a power of two is exact: |fraction| < 2³⁰.
        var fraction = ToInt32((movement - whole) * Scale);

        // Both terms are below 2³⁰ in absolute value, so the sum fits in an int.
        var sum = checked(remainder + fraction);
        var carry = sum / Scale;
        var units = checked(whole + carry);
        if (Math.Abs(units) > cap)
        {
            return (Math.Sign(units) * cap, 0);
        }

        return (units, sum - (carry * Scale));
    }

    // Truncates toward zero; anything that does not fit throws (ADR-0004 D10).
    private static int ToInt32(double value) => checked((int)DetMath.ToInt64Checked(value));
}

/// <summary>
/// The local-inertial face of de Almeida and Bates with integer transport (agua-nucleo §3), with the θ diffusion
/// of the note of 2026-12-04 in ADR-0001. A positive flow goes from the first side to the second.
/// </summary>
internal sealed class SurfaceFlux
{
    // Each of the four faces of a cell may take at most a quarter of its water, so no cell goes below zero.
    private const int DonorShare = 4;

    // Acceleration of gravity, m/s²: a physical constant, not a design value.
    internal const double Gravity = 9.81;

    private const double CellSideMetres = GridResolve.CellSizeMm / 1000.0;

    // 0.1 L in m³.
    private const double UnitsPerCubicMetre = 10_000;

    private const double UnitDepthMetres = 1 / (CellSideMetres * CellSideMetres * UnitsPerCubicMetre);

    // Above this, the cube root is taken of an eighth, which keeps it inside the domain of DetMath.Log.
    private const double CubeRootLimit = 8;

    private readonly double _substepSeconds;
    private readonly double _theta;
    private readonly double _frictionFactor;
    private readonly double _minFlowDepth;

    public SurfaceFlux(WaterSolverParameters parameters, int substeps)
    {
        _substepSeconds = (double)parameters.StepSeconds / substeps;
        _theta = ToDouble(parameters.DiffusionTheta);
        _minFlowDepth = ToDouble(parameters.MinFlowDepthMetres);

        var roughness = ToDouble(parameters.ManningRoughness);
        _frictionFactor = Gravity * _substepSeconds * roughness * roughness;
        FilmUnits = LargestFilm();
    }

    /// <summary>
    /// The most water a cell can hold and still be a film: a face never carries flow between two cells that are
    /// both films, as the sheet over a face is never deeper than the water of one of its sides.
    /// </summary>
    public int FilmUnits { get; }

    public FaceMove Move(in FaceSide from, in FaceSide to, in FaceMemory memory)
    {
        var depth = (Math.Max(from.Surface, to.Surface) - Math.Max(from.Bed, to.Bed)) * UnitDepthMetres;
        if (IsFilm(depth))
        {
            return default;
        }

        var flow = Flow(depth, (to.Surface - from.Surface) * UnitDepthMetres / CellSideMetres, memory);
        var donor = flow > 0 ? from.Water : to.Water;

        var cap = donor * UnitDepthMetres * CellSideMetres / (DonorShare * _substepSeconds);
        flow = Math.Max(-cap, Math.Min(flow, cap));

        return Transport(flow, donor / DonorShare, memory.Remainder);
    }

    private bool IsFilm(double depthMetres) => depthMetres <= _minFlowDepth;

    // The same comparison as Move, so that the threshold follows lamina_minima to the last unit.
    private int LargestFilm()
    {
        var units = DetMath.ToInt64Checked(_minFlowDepth / UnitDepthMetres);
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

    private double Flow(double depth, double slope, in FaceMemory memory)
    {
        var carried = (_theta * memory.Flow) + ((1 - _theta) * memory.NeighbourFlow);
        var driven = carried - (Gravity * depth * _substepSeconds * slope);
        var friction = _frictionFactor * Math.Abs(memory.Flow) / (depth * depth * CubeRoot(depth));

        return driven / (1 + friction);
    }

    // Water moves in whole units, rounded towards zero; the rest waits in the face.
    private FaceMove Transport(double flow, int cap, int remainder)
    {
        var movement = flow * CellSideMetres * _substepSeconds * UnitsPerCubicMetre;
        var (units, left) = FaceCarry.Apply(movement, remainder, cap);

        return new FaceMove(flow, units, left);
    }

    internal static double CubeRoot(double value)
    {
        var scale = 1.0;
        while (value > CubeRootLimit)
        {
            value /= CubeRootLimit;
            scale *= 2;
        }

        return scale * DetMath.Pow(value, 1.0 / 3.0);
    }

    internal static double ToDouble(Ratio value) => (double)value.Numerator / value.Denominator;
}
