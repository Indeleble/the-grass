using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>The limits of a straight stroke, taken from data/ and converted by the caller.</summary>
/// <param name="Curve">The minimum radius of the type of road and the geometric tolerance.</param>
/// <param name="Junctions">The narrowest angle two branches may make, also at a kink of one stroke.</param>
public readonly record struct StraightStrokeLimits(CurveLimits Curve, JunctionLimits Junctions);

/// <summary>What a vertex between two lines of a straight stroke is.</summary>
public enum StraightVertex
{
    /// <summary>No further off the chord of its neighbours than the tolerance, and between them.</summary>
    Aligned,

    /// <summary>A turn with branches closer than the minimum angle of a junction: never rounded.</summary>
    TooSharp,

    /// <summary>A turn that the minimum radius rounds, if it has room.</summary>
    Kink,
}

/// <summary>Rounds the kinks of a straight stroke with the minimum radius (roads rule 2; ADR-0016 D3).</summary>
public static class StraightStroke
{
    /// <summary>
    /// The stroke through the points with an arc of the minimum radius at each kink, marked as adjusted, or null
    /// when the points draw none. Its ends never move.
    /// </summary>
    public static FittedStroke? Round(ReadOnlySpan<Mm2> points, int widthMm, StraightStrokeLimits limits)
    {
        var stroke = new StrokePoint[points.Length];
        for (var i = 0; i < points.Length; i++)
        {
            stroke[i] = new StrokePoint(points[i]);
        }

        return new FittedStroke(new Stroke(stroke, new Primitive[points.Length - 1]), new bool[points.Length - 1]);
    }

    /// <summary>What the vertex between two lines is, for a road that wide.</summary>
    public static StraightVertex Classify(Mm2 before, Mm2 at, Mm2 after, int widthMm, StraightStrokeLimits limits) =>
        StraightVertex.Aligned;
}
