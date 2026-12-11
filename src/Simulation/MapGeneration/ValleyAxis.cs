using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// The smooth axis of the valley, the reference of its bands (ADR-0009 D2): straight and square to the edge
/// where it enters and leaves, and one bend, the start curve, at its closest point to the map centre. Built
/// in a frame where it flows along u and then turned to one of the four directions. Only polynomials.
/// </summary>
internal sealed class ValleyAxis
{
    // Spacing of the polyline: the side of a cell. Technical, not a design value.
    private const double SampleM = 2;

    // Mathematical constants of the quintics below: the largest second derivative of 10t^3 - 15t^4 + 6t^5
    // (10 / sqrt 3), and how far that of t^2 (1 - t)^3 / 2 goes against its sign away from t = 0.
    private const double EaseCurvature = 5.7735026918962576;
    private const double BendBackCurvature = 0.36;

    private ValleyAxis(Polyline line, double apexAbscissa)
    {
        Line = line;
        ApexAbscissa = apexAbscissa;
    }

    public Polyline Line { get; }

    /// <summary>Distance along the axis to the vertex of the start curve.</summary>
    public double ApexAbscissa { get; }

    public static ValleyAxis Build(MapGenerationData data, Rolls rolls)
    {
        var shape = Shape.Roll(data, rolls);
        var half = (int)Math.Ceiling(shape.Size / (2 * SampleM));
        var points = new MapPoint[(2 * half) + 1];
        for (var i = 0; i < points.Length; i++)
        {
            // The middle sample is the apex, exactly.
            var u = shape.Size / 2 * i / half;
            points[i] = shape.ToMap(u, shape.AsideAt(u));
        }

        var line = new Polyline(points);
        return new ValleyAxis(line, line.ArcLengthAt(half));
    }

    public MapPoint PointAt(double abscissa)
    {
        var (segment, fraction) = Line.Locate(abscissa);
        var (a, b) = (Line[segment], Line[segment + 1]);
        return new MapPoint(a.X + ((b.X - a.X) * fraction), a.Z + ((b.Z - a.Z) * fraction));
    }

    /// <summary>The point <paramref name="aside"/> metres to one side of the axis.</summary>
    public MapPoint PointAt(double abscissa, double aside)
    {
        var (segment, fraction) = Line.Locate(abscissa);
        var (a, b) = (NormalAt(segment), NormalAt(segment + 1));
        var (x, z) = (a.X + ((b.X - a.X) * fraction), a.Z + ((b.Z - a.Z) * fraction));
        var unit = aside / DetMath.Sqrt((x * x) + (z * z));
        var on = PointAt(abscissa);
        return new MapPoint(on.X + (x * unit), on.Z + (z * unit));
    }

    private MapPoint NormalAt(int vertex)
    {
        var a = Line[Math.Max(vertex - 1, 0)];
        var b = Line[Math.Min(vertex + 1, Line.Count - 1)];
        var length = a.DistanceTo(b);
        return new MapPoint((a.Z - b.Z) / length, (b.X - a.X) / length);
    }

    // The lateral position v(u): from the entry to the apex and from the apex to the exit, one quintic each,
    // so that the curve is C2 and its curvature at the apex is the one rolled.
    private readonly record struct Shape(
        double Size, double Straight, double Entry, double Apex, double Exit, double ApexCurvature, int Turns)
    {
        public static Shape Roll(MapGenerationData data, Rolls rolls)
        {
            var (river, technical) = (data.River, data.TechnicalShape);
            double size = river.MapSizeM;
            var half = size / 2;
            var corner = river.MinRiverToCornerDistanceM;
            var span = half - river.RiverStraightEdgeLengthM;

            var reach = Math.Min(river.MaxChannelToCentreDistanceM, half - corner);
            var apex = half + rolls.Uniform(-reach, reach, 0);
            var radius = rolls.Uniform(technical.MinCurveRadiusM, technical.MaxStartCurveRadiusM, 1);
            var curvature = rolls.Coin(2) ? 1 / radius : -1 / radius;

            // The widest the ends may be from the apex without bending tighter than the minimum radius.
            var widest = (1 - BendBackCurvature) * span * span / (EaseCurvature * technical.MinCurveRadiusM);
            var entry = Math.Clamp(apex + rolls.Uniform(-widest, widest, 3), corner, size - corner);
            var exit = Math.Clamp(apex + rolls.Uniform(-widest, widest, 4), corner, size - corner);
            var turns = (int)rolls.Below(4, 5);
            return new Shape(size, river.RiverStraightEdgeLengthM, entry, apex, exit, curvature, turns);
        }

        public double AsideAt(double u)
        {
            var downstream = u > Size / 2;
            var span = (Size / 2) - Straight;
            var fromApex = (downstream ? u - (Size / 2) : (Size / 2) - u) / span;
            var end = downstream ? Exit : Entry;
            if (fromApex >= 1)
            {
                return end;
            }

            var t = fromApex;
            var ease = t * t * t * (10 + (t * ((6 * t) - 15)));
            var bend = t * t * (1 - t) * (1 - t) * (1 - t) / 2;
            return Apex + ((end - Apex) * ease) + (ApexCurvature * span * span * bend);
        }

        // Quarter turns, which keep the left bank on the left.
        public MapPoint ToMap(double u, double v) => Turns switch
        {
            0 => new MapPoint(u, v),
            1 => new MapPoint(Size - v, u),
            2 => new MapPoint(Size - u, Size - v),
            _ => new MapPoint(v, Size - u),
        };
    }
}
