using System;
using System.Collections.Generic;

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
/// <remarks>
/// The samples are simplified. A vertex that is left is smooth when the circle through it and its neighbours
/// stays within the tolerance of both legs: the curve goes through it with biarcs. Otherwise it is a kink,
/// rounded with the minimum radius and marked as adjusted. A kink with no room for that radius is dropped,
/// and so is the sharper of two that do not leave room for each other. Both ends of the stroke never move.
/// </remarks>
public static class StrokeFitting
{
    /// <summary>The fitted stroke, or null when the samples draw none.</summary>
    public static FittedStroke? Fit(ReadOnlySpan<Mm2> samples, FreeStrokeLimits limits)
    {
        var distinct = Distinct(samples, limits.Curve.ToleranceMm);
        if (distinct.Count < 2)
        {
            return null;
        }

        var vertices = new List<Vertex>();
        foreach (var point in Simplification.Simplify(distinct.ToArray(), limits.StrokeToleranceMm))
        {
            vertices.Add(new Vertex(point));
        }

        // Each failed attempt drops a vertex or turns a smooth one into a kink, so this ends.
        while (HasLength(vertices))
        {
            if (new Attempt(vertices, limits).Build() is { } fitted)
            {
                return fitted;
            }
        }

        return null;
    }

    private static List<Mm2> Distinct(ReadOnlySpan<Mm2> samples, int toleranceMm)
    {
        var distinct = new List<Mm2>();
        foreach (var sample in samples)
        {
            if (distinct.Count == 0
                || Leg.Between(distinct[^1], sample).LengthSquared >= (Int128)toleranceMm * toleranceMm)
            {
                distinct.Add(sample);
            }
        }

        return distinct;
    }

    private static bool HasLength(List<Vertex> vertices) =>
        vertices.Count > 2 || (vertices.Count == 2 && vertices[0].Point != vertices[1].Point);

    // A vertex of the simplified stroke. What a failed attempt learns is written on it.
    private sealed class Vertex(Mm2 point)
    {
        public Mm2 Point { get; } = point;

        public bool IsForcedKink { get; set; }

        /// <summary>A vertex was dropped between this one and the next.</summary>
        public bool HasDroppedAfter { get; set; }
    }

    // The arc that rounds a kink: how far from the vertex it starts and ends, along each leg.
    private readonly record struct Fillet(long Reach, Mm2 Start, FittedPart Arc);

    private sealed class Attempt
    {
        // Technical values: the arc of a kink aims just over the minimum, and grows by one part in 512 while
        // rounding to the grid leaves it under, or turned away from a leg.
        private const int GridMarginMm = 1;
        private const int GrowthShift = 9;

        // Technical value: two arcs that meet on a leg could cross by the rounding of their ends.
        private const int LegMarginMm = 2;

        private readonly List<Vertex> _vertices;
        private readonly FreeStrokeLimits _limits;
        private readonly Tangent?[] _smooth;
        private readonly Fillet?[] _fillets;
        private readonly List<StrokePoint> _points = [];
        private readonly List<Primitive> _primitives = [];
        private readonly List<bool> _adjusted = [];
        private Tangent _heading;

        public Attempt(List<Vertex> vertices, FreeStrokeLimits limits)
        {
            _vertices = vertices;
            _limits = limits;
            _smooth = new Tangent?[vertices.Count];
            _fillets = new Fillet?[vertices.Count];
        }

        private int MinRadiusMm => _limits.Curve.MinRadiusMm;

        private Mm2 Position => _points[^1].Position;

        /// <summary>The stroke, or null after changing the vertices so that the next attempt differs.</summary>
        public FittedStroke? Build()
        {
            if (!TryRoundKinks() || !TryMakeRoom())
            {
                return null;
            }

            _points.Add(new StrokePoint(_vertices[0].Point));
            for (var i = 0; i < _vertices.Count - 1; i++)
            {
                if (!TryAddLeg(i))
                {
                    return null;
                }
            }

            return new FittedStroke(new Stroke(_points.ToArray(), _primitives.ToArray()), _adjusted.ToArray());
        }

        private bool TryRoundKinks()
        {
            for (var i = 1; i < _vertices.Count - 1; i++)
            {
                _smooth[i] = _vertices[i].IsForcedKink ? null : SmoothTangent(i);
                if (_smooth[i] is not null)
                {
                    continue;
                }

                _fillets[i] = RoundKink(i);
                if (_fillets[i] is null)
                {
                    Drop(i);

                    return false;
                }
            }

            return true;
        }

        // The tangent of the circle through the vertex and its neighbours, if it stays close to both legs.
        private Tangent? SmoothTangent(int i)
        {
            var (before, point, after) = (_vertices[i - 1].Point, _vertices[i].Point, _vertices[i + 1].Point);
            var (arriving, leaving) = (Leg.Between(before, point), Leg.Between(point, after));
            var x = (arriving.X * leaving.LengthSquared) + (leaving.X * arriving.LengthSquared);
            var z = (arriving.Z * leaving.LengthSquared) + (leaving.Z * arriving.LengthSquared);
            if (x == 0 && z == 0)
            {
                return null;
            }

            return StaysClose(point, before, Biarc.Heading(-x, -z)) && StaysClose(point, after, Biarc.Heading(x, z))
                ? Biarc.Heading(x, z)
                : null;
        }

        private bool StaysClose(Mm2 from, Mm2 to, Tangent departure) =>
            Biarc.Arc(from, to, departure, 0) is { } arc
            && Math.Abs(arc.Primitive.SagittaMm) <= _limits.StrokeToleranceMm;

        private Fillet? RoundKink(int i)
        {
            var point = _vertices[i].Point;
            var arriving = Leg.Between(_vertices[i - 1].Point, point);
            var leaving = Leg.Between(point, _vertices[i + 1].Point);
            var across = Int128.Abs(((Int128)arriving.X * leaving.Z) - ((Int128)arriving.Z * leaving.X));
            var along = ((Int128)arriving.X * leaving.X) + ((Int128)arriving.Z * leaving.Z);

            // The reach is the radius times the tangent of half the turn: across / (lengths + along).
            var divisor = Exact.Root((UInt128)(arriving.LengthSquared * leaving.LengthSquared)) + along;
            var room = Math.Min(arriving.Length(), leaving.Length());
            var departure = Biarc.Heading(arriving.X, arriving.Z);
            var arrival = Biarc.Heading(leaving.X, leaving.Z);
            for (long radius = MinRadiusMm + GridMarginMm; divisor > 0; radius += Math.Max(1, radius >> GrowthShift))
            {
                var reach = ((radius * across) + divisor - 1) / divisor;
                if (reach > room || reach == 0)
                {
                    break;
                }

                var start = arriving.Along(point, -(long)reach);
                var end = leaving.Along(point, (long)reach);
                if (Biarc.Arc(start, end, departure, MinRadiusMm) is { } arc
                    && Biarc.ArrivesAlong(start, arc, arrival)
                    && Biarc.ArrivesAlong(end, new FittedPart(start, new Primitive(-arc.Primitive.SagittaMm), false),
                        Biarc.Reversed(departure)))
                {
                    return new Fillet((long)reach, start, arc with { IsAdjusted = true });
                }
            }

            return null;
        }

        private bool TryMakeRoom()
        {
            for (var i = 1; i < _vertices.Count - 2; i++)
            {
                if (_fillets[i] is not { } first || _fillets[i + 1] is not { } second)
                {
                    continue;
                }

                var length = Leg.Between(_vertices[i].Point, _vertices[i + 1].Point).Length();
                if (first.Reach + second.Reach + LegMarginMm > length)
                {
                    Drop(first.Reach >= second.Reach ? i : i + 1);

                    return false;
                }
            }

            return true;
        }

        private void Drop(int i)
        {
            _vertices[i - 1].HasDroppedAfter = true;
            _vertices.RemoveAt(i);

            // Without the vertex, a stroke that went out and back has its neighbours on one point.
            if (_vertices[i - 1].Point == _vertices[i].Point)
            {
                _vertices.RemoveAt(i < _vertices.Count - 1 ? i : i - 1);
            }
        }

        // What goes from the vertex, or from the arc that rounds it, to the next one and round it.
        private bool TryAddLeg(int i)
        {
            var next = i + 1;
            var target = _fillets[next]?.Start ?? _vertices[next].Point;
            var chord = Biarc.Heading(
                (long)_vertices[next].Point.X - _vertices[i].Point.X,
                (long)_vertices[next].Point.Z - _vertices[i].Point.Z);
            var isAdjusted = _vertices[i].HasDroppedAfter;
            if (_smooth[i] is null && _smooth[next] is null)
            {
                Add(new FittedPart(target, new Primitive(0), isAdjusted));
                _heading = chord;
            }
            else if (!TryAddCurve(i, target, chord, isAdjusted))
            {
                // Only a smooth vertex can bend the leg: it becomes a kink in the next attempt.
                _vertices[_smooth[next] is null ? i : next].IsForcedKink = true;

                return false;
            }

            // Whatever came before ends where the arc of the kink starts.
            if (_fillets[next] is { } fillet)
            {
                Add(fillet.Arc);
            }

            return true;
        }

        private bool TryAddCurve(int i, Mm2 target, Tangent chord, bool isAdjusted)
        {
            var next = i + 1;
            if (i == 0)
            {
                // Nothing fixes how the stroke starts: one arc, found backwards from where it has to arrive.
                return TryAddStart(target, _smooth[next]!.Value, isAdjusted);
            }

            var departure = _smooth[i] is null ? chord : _heading;
            if (next == _vertices.Count - 1)
            {
                return Biarc.Arc(Position, target, departure, MinRadiusMm) is { } last
                    && Add(last, isAdjusted);
            }

            if (!Biarc.TryJoin((Position, departure), (target, _smooth[next] ?? chord), MinRadiusMm, out var fit))
            {
                return false;
            }

            for (var part = 0; part < fit.Count; part++)
            {
                Add(fit[part], isAdjusted);
            }

            return true;
        }

        private bool TryAddStart(Mm2 target, Tangent arrival, bool isAdjusted)
        {
            if (Biarc.Arc(target, Position, Biarc.Reversed(arrival), MinRadiusMm) is not { } reversed)
            {
                return false;
            }

            var sagitta = -reversed.Primitive.SagittaMm;

            return Add(new FittedPart(target, new Primitive(sagitta), false), isAdjusted);
        }

        private bool Add(FittedPart part, bool isAdjusted) => Add(part with { IsAdjusted = isAdjusted });

        private bool Add(FittedPart part)
        {
            // Shorter than the grid, it adds nothing.
            if (part.End != Position)
            {
                var start = Position;
                _points.Add(new StrokePoint(part.End));
                _primitives.Add(part.Primitive);
                _adjusted.Add(part.IsAdjusted);
                _heading = Tangent.AtEndOf(start, part.End, part.Primitive.SagittaMm);
            }

            return true;
        }
    }
}
