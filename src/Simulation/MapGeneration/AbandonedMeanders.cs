using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>One arc of the old river, left in the floodplain.</summary>
internal sealed record AbandonedMeander(MapPoint Centre, Polyline Line)
{
    /// <summary>The distance along the axis of the valley of the centre of the arc.</summary>
    public double Abscissa { get; init; }
}

/// <summary>The shape of an arc beside the axis: how far its centre is, its radius and how much of a turn.</summary>
internal readonly record struct ArcShape(double CentreAside, double Radius, double ApertureDeg);

/// <summary>
/// The abandoned meanders of rule 4: closed arcs of the floodplain, their floor the depth under it, which no
/// water of the channel can reach.
/// </summary>
internal sealed class AbandonedMeanders
{
    // Spacing of the polyline of an arc: the side of a cell. Technical, not a design value.
    private const double SampleM = 2;

    // How far, in arcs of the pond, the meanders stay from the vertex of the start curve, on both banks.
    private const double ApexClearM = 200;

    private readonly double _halfWidth;
    private readonly double _floorOverValley;

    private AbandonedMeanders(IReadOnlyList<AbandonedMeander> arcs, MapGenerationData data)
    {
        Arcs = arcs;
        _halfWidth = data.Landforms.MeanderWidthM / 2;
        _floorOverValley = data.Valley.FloodplainHeightAboveChannelM - data.Landforms.MeanderDepthM;
    }

    public IReadOnlyList<AbandonedMeander> Arcs { get; }

    /// <summary>An arc that bulges away from the axis, on one side of it.</summary>
    /// <param name="side">1 or -1, as in <see cref="ValleyAxis.PointAt(double, double)"/>.</param>
    public static AbandonedMeander Arc(ValleyAxis axis, double abscissa, int side, ArcShape shape)
    {
        var centre = axis.PointAt(abscissa, side * shape.CentreAside);
        var outward = Direction(axis.PointAt(abscissa), axis.PointAt(abscissa, side));
        var downstream = Direction(axis.PointAt(abscissa - SampleM), axis.PointAt(abscissa + SampleM));

        var half = shape.ApertureDeg * Math.PI / 360;
        var points = new MapPoint[(int)Math.Ceiling(2 * half * shape.Radius / SampleM) + 1];
        for (var i = 0; i < points.Length; i++)
        {
            // DetMath takes angles from 0 to a full turn: the angle by its size and its side restored.
            var angle = half * ((2.0 * i / (points.Length - 1)) - 1);
            var (cos, sin) = (DetMath.Cos(Math.Abs(angle)), Math.CopySign(DetMath.Sin(Math.Abs(angle)), angle));
            points[i] = new MapPoint(
                centre.X + (shape.Radius * ((cos * outward.X) + (sin * downstream.X))),
                centre.Z + (shape.Radius * ((cos * outward.Z) + (sin * downstream.Z))));
        }

        return new AbandonedMeander(centre, new Polyline(points)) { Abscissa = abscissa };
    }

    /// <summary>
    /// The meanders of a valley, one per slot of its length so that they never meet, on a bank each. On the
    /// outer bank near the start curve there is no floodplain, so there they go to the other one.
    /// </summary>
    public static AbandonedMeanders Place(ValleyProfile profile, ValleyAxis axis, MapGenerationData data, Rolls rolls)
    {
        var landforms = data.Landforms;
        var radius = landforms.MeanderRadiusM;
        var reach = radius + landforms.MeanderWidthM;
        var free = FreeStretches.Of(reach, axis.Line.Length - reach)
            .Without(axis.ApexAbscissa - ApexClearM, axis.ApexAbscissa + ApexClearM);

        var arcs = new AbandonedMeander[landforms.AbandonedMeanders];
        for (var i = 0; i < arcs.Length; i++)
        {
            var abscissa = free.At((i + rolls.Uniform(0.2, 0.8, (ulong)i, 0)) / arcs.Length);
            var outer = profile.OuterIsPositive ? 1 : -1;
            var side = rolls.Coin((ulong)i, 1) ? 1 : -1;
            if (side == outer && Math.Abs(abscissa - axis.ApexAbscissa) < data.TechnicalShape.FloodplainTransitionM + reach)
            {
                side = -side;
            }

            var shape = new ArcShape(
                CentreAside(data, rolls.Uniform(0, 1, (ulong)i, 2)), radius, data.TechnicalShape.MeanderApertureDeg);
            arcs[i] = Arc(axis, abscissa, side, shape);
        }

        return new AbandonedMeanders(arcs, data);
    }

    /// <summary>The surface with the meanders cut into it.</summary>
    /// <param name="ground">The height of the valley here.</param>
    public ProfileSample Carve(in ProfileSample surface, MapPoint at, double ground)
    {
        var floor = ground + _floorOverValley;
        foreach (var arc in Arcs)
        {
            var reach = arc.Centre.DistanceTo(arc.Line[0]) + _halfWidth;
            if (floor < surface.Height && at.DistanceTo(arc.Centre) <= reach && arc.Line.DistanceTo(at) <= _halfWidth)
            {
                return new ProfileSample(floor, ValleyForm.AbandonedMeander, 0);
            }
        }

        return surface;
    }

    // Where the whole arc lies in the floodplain, beyond the dry bed; "at" picks within what room there is.
    private static double CentreAside(MapGenerationData data, double at)
    {
        var (radius, width) = (data.Landforms.MeanderRadiusM, data.Landforms.MeanderWidthM);
        var bed = data.Valley.DryBedWidthM / 2;
        var back = Math.Max(-DetMath.Cos(data.TechnicalShape.MeanderApertureDeg * Math.PI / 360), 0);
        var nearest = bed + width + (radius * back);
        var farthest = Math.Max(bed + data.Valley.FloodplainWidthM - radius - width, nearest);
        return nearest + ((farthest - nearest) * at);
    }

    private static MapPoint Direction(MapPoint from, MapPoint to)
    {
        var length = from.DistanceTo(to);
        return new MapPoint((to.X - from.X) / length, (to.Z - from.Z) / length);
    }
}

/// <summary>What is left of a stretch of the axis once the places already taken are cut out.</summary>
internal sealed class FreeStretches
{
    private readonly List<(double From, double To)> _stretches;

    private FreeStretches(List<(double From, double To)> stretches) => _stretches = stretches;

    public static FreeStretches Of(double from, double to) => new([(from, to)]);

    public FreeStretches Without(double from, double to) => new(
    [
        .. _stretches
            .SelectMany(s => new[] { (s.From, To: Math.Min(s.To, from)), (From: Math.Max(s.From, to), s.To) })
            .Where(s => s.To > s.From),
    ]);

    /// <summary>The place at a fraction, from 0 to 1, of the length that is free.</summary>
    public double At(double fraction)
    {
        var left = fraction * _stretches.Sum(s => s.To - s.From);
        foreach (var (from, to) in _stretches)
        {
            if (left <= to - from)
            {
                return from + left;
            }

            left -= to - from;
        }

        return _stretches[^1].To;
    }
}
