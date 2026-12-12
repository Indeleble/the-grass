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
/// The samples are simplified. The curve goes through each vertex that is left, along the tangent of the
/// circle through it and its neighbours, while it stays within the tolerance of the legs. A vertex where it
/// cannot is a kink, rounded with the minimum radius and marked as adjusted. A kink with no room for that
/// radius is dropped, and so is the sharper of two that leave no room for each other. Both ends of the stroke
/// never move.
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

        // Two equal points are a stroke that came back before straying from where it started.
        var points = Simplification.Simplify(distinct.ToArray(), limits.StrokeToleranceMm);

        return points.Count == 2 && points[0] == points[1] ? null : new Fitting(points, limits).Run();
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

    // A vertex of the simplified stroke, with what has been worked out about it.
    private sealed class Vertex(Mm2 point)
    {
        public Mm2 Point { get; } = point;

        public bool IsKink { get; set; }

        /// <summary>A vertex was dropped between this one and the next.</summary>
        public bool HasDroppedAfter { get; set; }

        /// <summary>Whether the next two are up to date with the neighbours.</summary>
        public bool IsKnown { get; set; }

        /// <summary>The tangent of the curve through the vertex; none at an end or a kink.</summary>
        public Tangent? Smooth { get; set; }

        public Fillet? Fillet { get; set; }
    }

    // Builds the stroke one leg at a time. A leg that cannot be built changes a vertex, and only what that
    // vertex touches is built again: each change drops a vertex or makes a kink, so it ends.
    private sealed class Fitting
    {
        // Technical value: two arcs that meet on a leg could cross by the rounding of their ends.
        private const int LegMarginMm = 2;

        // Technical value: what rounding to the grid can add to the distance of a curve from its leg.
        private const int GridMarginMm = 1;

        // A change of a vertex reaches the legs from two before it.
        private const int LegsTouchedBefore = 2;

        private readonly List<Vertex> _vertices;
        private readonly FreeStrokeLimits _limits;
        private readonly List<FittedPart> _parts = [];

        // For each leg built, how many parts there were before it and which way they were going.
        private readonly List<(int Parts, Tangent Heading)> _marks = [];
        private Tangent _heading;

        public Fitting(List<Mm2> points, FreeStrokeLimits limits)
        {
            _vertices = points.ConvertAll(point => new Vertex(point));
            _limits = limits;
            LeaveOutFinalExcursion();
        }

        // Before anything is worked out: the fillet or the tangent that the tip of the excursion asks of the
        // corner it leaves from can drop or bend the vertices before it, and dropping the tip later does not
        // bring them back.
        private void LeaveOutFinalExcursion()
        {
            // The longest way retraced first: its tip is as many legs before the end as the way back has.
            var legs = (_vertices.Count - 1) / 2;
            while (legs > 0)
            {
                if (!EndsRetracing(legs))
                {
                    legs--;
                    continue;
                }

                _vertices.RemoveRange(_vertices.Count - (2 * legs), 2 * legs);
                if (_vertices.Count > 1)
                {
                    _vertices[^2].HasDroppedAfter = true;
                }

                // What is left may end in another excursion.
                legs = (_vertices.Count - 1) / 2;
            }
        }

        private bool EndsRetracing(int legs)
        {
            var tip = _vertices.Count - 1 - legs;
            for (var i = 1; i <= legs; i++)
            {
                if (_vertices[tip - i].Point != _vertices[tip + i].Point)
                {
                    return false;
                }
            }

            return true;
        }

        private int MinRadiusMm => _limits.Curve.MinRadiusMm;

        private Mm2 Position => _parts.Count == 0 ? _vertices[0].Point : _parts[^1].End;

        public FittedStroke? Run()
        {
            var leg = 0;
            while (leg < _vertices.Count - 1)
            {
                _marks.RemoveRange(leg, _marks.Count - leg);
                _marks.Add((_parts.Count, _heading));
                leg = TryAddLeg(leg, out var changed) ? leg + 1 : Rewind(changed);
            }

            return _parts.Count == 0 ? null : Result();
        }

        private FittedStroke Result()
        {
            var points = new StrokePoint[_parts.Count + 1];
            var primitives = new Primitive[_parts.Count];
            var adjusted = new bool[_parts.Count];
            points[0] = new StrokePoint(_vertices[0].Point);
            for (var i = 0; i < _parts.Count; i++)
            {
                points[i + 1] = new StrokePoint(_parts[i].End);
                primitives[i] = _parts[i].Primitive;
                adjusted[i] = _parts[i].IsAdjusted;
            }

            return new FittedStroke(new Stroke(points, primitives), adjusted);
        }

        private int Rewind(int changed)
        {
            var leg = Math.Max(0, changed - LegsTouchedBefore);
            (var parts, _heading) = _marks[leg];
            _parts.RemoveRange(parts, _parts.Count - parts);

            return leg;
        }

        // Both ends worked out, and room on the leg for the arcs of both.
        private bool TryPrepare(int i, out int changed)
        {
            changed = i;
            if (!TryKnow(i))
            {
                return false;
            }

            changed = i + 1;
            if (!TryKnow(i + 1))
            {
                return false;
            }

            var (from, to) = (_vertices[i], _vertices[i + 1]);
            if (from.Fillet is { } first && to.Fillet is { } second
                && first.Reach + second.Reach + LegMarginMm > Leg.Between(from.Point, to.Point).Length())
            {
                changed = first.Reach >= second.Reach ? i : i + 1;
                Drop(changed);

                return false;
            }

            return true;
        }

        // What goes from the vertex, or from the arc that rounds it, to the next one and round it.
        private bool TryAddLeg(int i, out int changed)
        {
            if (!TryPrepare(i, out changed))
            {
                return false;
            }

            var (from, to) = (_vertices[i], _vertices[i + 1]);
            var chord = Leg.Between(from.Point, to.Point);
            var target = to.Fillet?.Start ?? to.Point;
            if (from.Smooth is null && to.Smooth is null)
            {
                Add(new FittedPart(target, new Primitive(0), from.HasDroppedAfter));
                _heading = chord.Heading();
            }
            else if (!TryAddCurve(i, target, chord))
            {
                changed = MakeKink(i, chord);

                return false;
            }

            // Whatever came before ends where the arc of the kink starts.
            if (to.Fillet is { } fillet)
            {
                Add(fillet.Arc);
            }

            return true;
        }

        // Works out whether the vertex is smooth or a kink. A kink that cannot be rounded is dropped.
        private bool TryKnow(int i)
        {
            var vertex = _vertices[i];
            if (vertex.IsKnown || i == 0 || i == _vertices.Count - 1)
            {
                return true;
            }

            var (before, after) = (_vertices[i - 1].Point, _vertices[i + 1].Point);
            vertex.Smooth = vertex.IsKink ? null : CircleTangent(before, vertex.Point, after);
            vertex.Fillet = vertex.Smooth is null
                ? Fillet.Round(before, vertex.Point, after, MinRadiusMm)
                : null;
            vertex.IsKnown = vertex.Smooth is not null || vertex.Fillet is not null;
            if (!vertex.IsKnown)
            {
                Drop(i);

                return false;
            }

            return true;
        }

        // The tangent at the middle one of the circle through three points, if the way goes forward there.
        private static Tangent? CircleTangent(Mm2 before, Mm2 point, Mm2 after)
        {
            var (arriving, leaving) = (Leg.Between(before, point), Leg.Between(point, after));
            var x = (arriving.X * leaving.LengthSquared) + (leaving.X * arriving.LengthSquared);
            var z = (arriving.Z * leaving.LengthSquared) + (leaving.Z * arriving.LengthSquared);
            var isForward = (x * arriving.X) + (z * arriving.Z) > 0 && (x * leaving.X) + (z * leaving.Z) > 0;

            return isForward ? Biarc.Heading(x, z) : null;
        }

        // Only a smooth vertex can bend a leg. Of two, the one that bends it more.
        private int MakeKink(int i, Leg chord)
        {
            var (from, to) = (_vertices[i], _vertices[i + 1]);
            var isNext = from.Smooth is not { } first
                || (to.Smooth is { } second && Biarc.BendsMore(second, first, chord));
            var changed = isNext ? i + 1 : i;
            _vertices[changed].IsKink = true;
            _vertices[changed].IsKnown = false;

            return changed;
        }

        private void Drop(int i)
        {
            _vertices[i - 1].HasDroppedAfter = true;
            _vertices.RemoveAt(i);

            // Without the vertex, a stroke that went out and back has its neighbours on one point.
            if (_vertices[i - 1].Point == _vertices[i].Point)
            {
                var repeated = i < _vertices.Count - 1 ? i : i - 1;
                _vertices.RemoveAt(repeated);
                if (repeated > 0)
                {
                    _vertices[repeated - 1].HasDroppedAfter = true;
                }
            }

            for (var k = Math.Max(0, i - 1); k <= Math.Min(i, _vertices.Count - 1); k++)
            {
                _vertices[k].IsKnown = false;
                _vertices[k].Smooth = null;
                _vertices[k].Fillet = null;
            }
        }

        // Adds the curve of a leg with at least one smooth end, if it can be built and stays close to the leg.
        private bool TryAddCurve(int i, Mm2 target, Leg chord)
        {
            var from = _vertices[i];
            var isFreeEnd = i == 0 || i + 1 == _vertices.Count - 1;
            var fit = isFreeEnd ? OneArc(i, target, chord) : TwoArcs(i, target, chord);
            if (isFreeEnd && !(fit.HasSolution && StaysClose(fit, from.Point, chord)))
            {
                // A drawing that straightens towards its end bends less than one arc would.
                fit = TwoArcs(i, target, chord);
            }

            if (!fit.HasSolution || !StaysClose(fit, from.Point, chord))
            {
                return false;
            }

            for (var part = 0; part < fit.Count; part++)
            {
                Add(fit[part] with { IsAdjusted = from.HasDroppedAfter });
            }

            return true;
        }

        // Nothing fixes how the stroke starts or ends: one arc, from the side that is fixed.
        private CurveFit OneArc(int i, Mm2 target, Leg chord)
        {
            if (i == 0)
            {
                // A first leg that curves has a smooth vertex after it: found backwards from there.
                var backwards = Biarc.Reversed(_vertices[1].Smooth!.Value);

                return Biarc.Arc(target, Position, backwards, MinRadiusMm) is { } first
                    ? CurveFit.NoSolution.Followed(Biarc.Backwards(target, first))
                    : CurveFit.NoSolution;
            }

            var departure = _vertices[i].Smooth is null ? chord.Heading() : _heading;

            return Biarc.Arc(Position, target, departure, MinRadiusMm) is { } last
                ? CurveFit.NoSolution.Followed(last)
                : CurveFit.NoSolution;
        }

        // Where an end of the leg has no tangent of its own, that of the leg.
        private CurveFit TwoArcs(int i, Mm2 target, Leg chord)
        {
            var (from, to) = (_vertices[i], _vertices[i + 1]);
            var departure = i == 0 || from.Smooth is null ? chord.Heading() : _heading;

            return Biarc.Join((Position, departure), (target, to.Smooth ?? chord.Heading()), MinRadiusMm);
        }

        private bool StaysClose(CurveFit fit, Mm2 origin, Leg chord)
        {
            var reach = _limits.StrokeToleranceMm + GridMarginMm;
            for (var part = 0; part < fit.Count; part++)
            {
                if (Math.Abs(fit[part].Primitive.SagittaMm) > reach)
                {
                    return false;
                }
            }

            return fit.Count == 1
                || chord.Heading().IsAlmostOnLine(SubMmVector.Between(origin, fit[0].End), reach);
        }

        private void Add(FittedPart part)
        {
            // Shorter than the grid, it adds nothing.
            var start = Position;
            if (part.End != start)
            {
                _parts.Add(part);
                _heading = Tangent.AtEndOf(start, part.End, part.Primitive.SagittaMm);
            }
        }
    }
}
