using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>A control point of a stroke.</summary>
/// <param name="HeightTenthMm">The height fixed for the point, in tenths of a millimetre, if any.</param>
public readonly record struct StrokePoint(Mm2 Position, Anchor Anchor = default, int? HeightTenthMm = null);

/// <summary>
/// The canonical form of what is drawn: control points joined by lines and arcs (ADR-0016 D3). Immutable.
/// </summary>
/// <remarks>An arc over half a turn has to be split in two before the stroke is built.</remarks>
public sealed class Stroke
{
    private readonly StrokePoint[] _points;
    private readonly Primitive[] _primitives;

    /// <exception cref="ArgumentException">
    /// Fewer than two points, not one primitive between each pair, two consecutive points at the same position
    /// or a sagitta longer than half its chord.
    /// </exception>
    public Stroke(ReadOnlySpan<StrokePoint> points, ReadOnlySpan<Primitive> primitives)
    {
        if (points.Length < 2)
        {
            throw new ArgumentException("A stroke has at least two points.", nameof(points));
        }

        if (primitives.Length != points.Length - 1)
        {
            throw new ArgumentException("A stroke has one primitive between each two points.", nameof(primitives));
        }

        for (var i = 0; i < primitives.Length; i++)
        {
            var start = points[i].Position;
            var end = points[i + 1].Position;
            if (start == end)
            {
                throw new ArgumentException("Two consecutive points of a stroke cannot coincide.", nameof(points));
            }

            if (!ArcSampling.FitsItsChord(start, end, primitives[i].SagittaMm))
            {
                throw new ArgumentException(
                    $"The sagitta of primitive {i}, {primitives[i].SagittaMm} mm, is longer than half its chord.", nameof(primitives));
            }
        }

        _points = points.ToArray();
        _primitives = primitives.ToArray();
    }

    public ReadOnlySpan<StrokePoint> Points => _points;

    /// <summary>One fewer than <see cref="Points"/>: the i-th joins the points i and i + 1.</summary>
    public ReadOnlySpan<Primitive> Primitives => _primitives;
}
