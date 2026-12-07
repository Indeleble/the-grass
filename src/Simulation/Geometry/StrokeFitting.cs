using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>The limits of a free stroke, taken from data/ and converted to millimetres by the caller.</summary>
/// <param name="Curve">The minimum radius and the distance under which two points are the same.</param>
/// <param name="StrokeToleranceMm">How far the fit may stray from what was drawn.</param>
public readonly record struct FreeStrokeLimits(CurveLimits Curve, int StrokeToleranceMm);

/// <summary>A free stroke already turned into lines and arcs.</summary>
public sealed class FittedStroke
{
    private readonly bool[] _adjusted;

    internal FittedStroke(Stroke stroke, bool[] adjusted)
    {
        Stroke = stroke;
        _adjusted = adjusted;
    }

    /// <summary>The canonical form, which is what a command carries (ADR-0016 D3).</summary>
    public Stroke Stroke { get; }

    /// <summary>Whether the primitive leaves what was drawn to keep the minimum radius.</summary>
    public bool IsAdjusted(int primitive) => _adjusted[primitive];
}

/// <summary>Turns the samples of the cursor into lines and tangent arcs (ADR-0016 D3).</summary>
public static class StrokeFitting
{
    /// <summary>The fitted stroke, or null when the samples draw none.</summary>
    public static FittedStroke? Fit(ReadOnlySpan<Mm2> samples, FreeStrokeLimits limits) =>
        throw new NotImplementedException();
}
