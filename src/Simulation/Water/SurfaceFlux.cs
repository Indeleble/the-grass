using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Water;

/// <summary>
/// One side of a face. The surface and the bed are in water units of depth over the datum, so that they are
/// whole numbers and still water has exactly no slope.
/// </summary>
/// <param name="Water">What it holds, less what is in its ditch: a face without channel takes at most a quarter.</param>
/// <param name="ChannelShare">The most that a face with channel takes.</param>
internal readonly record struct FaceSide(long Surface, long Bed, int Water, int ChannelShare)
{
    public FaceSide(long surface, long bed, int water)
        : this(surface, bed, water, water / WaterKernelCoefficients.DonorShare)
    {
    }
}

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
    private const int Scale = WaterKernelCoefficients.RemainderScale;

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
/// of the notes of 2026-12-04 and 2026-12-28 in ADR-0001. A positive flow goes from the first side to the second.
/// </summary>
internal sealed class SurfaceFlux
{
    // Aliases for the classes that read them from here; the values live in WaterKernelCoefficients.
    internal const double Gravity = WaterKernelCoefficients.Gravity;
    private const double CellSideMetres = WaterKernelCoefficients.CellSideMetres;
    private const double UnitDepthMetres = WaterKernelCoefficients.UnitDepthMetres;

    // A unit conversion: a centimetre is 100 units of elevation (0.1 mm).
    private const long DepthUnitsPerCm = WaterKernelCoefficients.UnitsPerElevationUnit * 100;

    private readonly WaterKernelCoefficients _coefficients;
    private readonly DepthCubeRoots _cubeRoots;

    /// <param name="cubeRoots">Kept by the solver from one step to the next, as the roots do not change.</param>
    public SurfaceFlux(WaterSolverParameters parameters, int substeps, DepthCubeRoots cubeRoots)
    {
        _coefficients = new WaterKernelCoefficients(parameters, substeps);
        _cubeRoots = cubeRoots;
    }

    /// <summary>
    /// The most water a cell can hold and still be a film: between two cells that are both films, no sheet over the
    /// ground flows, as it is never deeper than the water of one of its sides. A channel may still carry it: a ditch is
    /// narrower than its cell, so the same water stands deeper in it.
    /// </summary>
    public int FilmUnits => _coefficients.FilmUnits;

    /// <summary>
    /// The sheet over a face, in water units of depth: negative when the water of both cells stays in their ditches,
    /// below the ground. A negative sheet is a film.
    /// </summary>
    public static long DepthUnits(in FaceSide from, in FaceSide to) =>
        Math.Max(from.Surface, to.Surface) - Math.Max(from.Bed, to.Bed);

    /// <summary>
    /// Whether a face with this sheet carries no flow. The depth in metres grows with the units, so comparing the
    /// units with <see cref="FilmUnits"/>, found with the same comparison in metres, gives the same answer.
    /// </summary>
    public bool IsFilm(long depthUnits) => depthUnits <= _coefficients.FilmUnits;

    /// <summary>Seconds of one substep.</summary>
    public double SubstepSeconds => _coefficients.SubstepSeconds;

    /// <summary>
    /// The move of a face that is not a film (<see cref="IsFilm"/>): the caller tests that first, so that a dry face
    /// reads none of its old flows.
    /// </summary>
    public FaceMove MoveSheet(in FaceSide from, in FaceSide to, in FaceMemory memory, long depthUnits)
    {
        var flow = SheetFlow(from, to, memory, depthUnits);
        var donor = flow > 0 ? from.Water : to.Water;

        var share = WaterKernelCoefficients.DonorShare;
        var cap = donor * UnitDepthMetres * CellSideMetres / (share * _coefficients.SubstepSeconds);
        flow = Math.Max(-cap, Math.Min(flow, cap));

        return Transport(flow, donor / share, memory.Remainder);
    }

    /// <summary>The new flow of the sheet (m²/s), before the donor cap.</summary>
    public double SheetFlow(in FaceSide from, in FaceSide to, in FaceMemory memory, long depthUnits)
    {
        var slope = (to.Surface - from.Surface) * UnitDepthMetres / CellSideMetres;
        var theta = _coefficients.Theta;
        var carried = (theta * memory.Flow) + ((1 - theta) * memory.NeighbourFlow);

        return Inertial(carried, memory.Flow, depthUnits, slope, walls: 1);
    }

    /// <summary>
    /// The new flow of a channel (m²/s), before the donor cap. Its walls rub too: with the hydraulic radius of the
    /// rectangular section, width × depth / (width + 2 × wall), the friction of the bed is multiplied by
    /// ((width + 2 × wall) / width)^(4/3) (ADR-0020, note of 2026-12-29). The wall is wet up to the surface or up to
    /// the ground, whichever is lower: over a flooded channel there is only water at the sides.
    /// </summary>
    /// <param name="oldFlow">The old flow of the channel.</param>
    /// <param name="depthUnits">The depth over the bed of the channel, not a film.</param>
    /// <param name="slope">Fall of the surface per metre, negative towards the second side.</param>
    /// <param name="channel">The channel of the face; with its bed above the ground it has no walls.</param>
    public double ChannelFlow(double oldFlow, long depthUnits, double slope, in ChannelFace channel)
    {
        // The roots come from the table of depths: the width and the wetted perimeter are whole units too, and
        // the quotient of their roots is the root of the quotient.
        var width = channel.WidthCm * DepthUnitsPerCm;
        var ditch = Math.Max(0L, channel.BedUnits * WaterKernelCoefficients.UnitsPerElevationUnit);
        var perimeter = width + (2 * Math.Min(depthUnits, ditch));
        var walls = (double)perimeter / width * (_cubeRoots.Of(perimeter) / _cubeRoots.Of(width));

        return Inertial(oldFlow, oldFlow, depthUnits, slope, walls);
    }

    /// <summary>
    /// The local-inertial flow (m²/s) with semi-implicit friction, the same for the sheet and for a channel.
    /// </summary>
    /// <param name="carried">The old flow that the slope changes.</param>
    /// <param name="oldFlow">The old flow of the face, which the friction reads.</param>
    /// <param name="depthUnits">The depth that moves, not a film.</param>
    /// <param name="slope">Fall of the surface per metre, negative towards the second side.</param>
    /// <param name="walls">How many times the friction of the bed that of the whole section is.</param>
    private double Inertial(double carried, double oldFlow, long depthUnits, double slope, double walls)
    {
        var depth = depthUnits * UnitDepthMetres;
        var driven = carried - (Gravity * depth * _coefficients.SubstepSeconds * slope);
        var friction = _coefficients.FrictionFactor * Math.Abs(oldFlow) * walls
            / (depth * depth * _cubeRoots.Of(depthUnits));

        return driven / (1 + friction);
    }

    // Water moves in whole units, rounded towards zero; the rest waits in the face.
    private FaceMove Transport(double flow, int cap, int remainder)
    {
        var movement =
            flow * CellSideMetres * _coefficients.SubstepSeconds * WaterKernelCoefficients.UnitsPerCubicMetre;
        var (units, left) = FaceCarry.Apply(movement, remainder, cap);

        return new FaceMove(flow, units, left);
    }

    internal static double CubeRoot(double value)
    {
        var scale = 1.0;
        while (value > WaterKernelCoefficients.CubeRootLimit)
        {
            value /= WaterKernelCoefficients.CubeRootLimit;
            scale *= 2;
        }

        return scale * DetMath.Pow(value, 1.0 / 3.0);
    }

    internal static double ToDouble(Ratio value) => WaterKernelCoefficients.ToDouble(value);
}
