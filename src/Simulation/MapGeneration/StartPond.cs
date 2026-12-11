using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// The pond of the start (rule 3; ADR-0009 D2): an arc of the old river beside the vertex of the start curve, on
/// its outer bank, whose floor lies under the channel bed, and the straight connection from its nearer end to the
/// channel. It is a piece. Its width is that of a meander and its walls slope like a scarp.
/// </summary>
internal sealed class StartPond
{
    // Spacing of the polyline of the arc: the side of a cell. Technical, not a design value.
    private const double SampleM = 2;

    private readonly Polyline _arc;
    private readonly MapPoint _centre;
    private readonly MapPoint _mouth;
    private readonly double _halfWidth;
    private readonly double _depth;
    private readonly double _wallTangent;
    private readonly double _reach;

    private StartPond(Polyline arc, MapPoint centre, MapPoint mouth, MapGenerationData data)
    {
        _arc = arc;
        _centre = centre;
        _mouth = mouth;
        _halfWidth = data.Landforms.MeanderWidthM / 2;
        _depth = data.Landforms.PondDepthM;
        _wallTangent = WallTangent(data);

        // Nothing farther than this from the centre of the arc is carved.
        _reach = data.Landforms.MeanderRadiusM + _halfWidth + WallRun(data) + centre.DistanceTo(mouth);
    }

    /// <summary>How far downstream of the vertex of the start curve the pond reaches.</summary>
    public static double AlongReach(MapGenerationData data) =>
        data.TechnicalShape.PondApexDistanceM + data.Landforms.MeanderRadiusM + (data.Landforms.MeanderWidthM / 2)
        + WallRun(data);

    /// <summary>
    /// The data the channel is traced with: its straight stretch about the vertex covers the whole pond, which it
    /// would otherwise cut across.
    /// </summary>
    public static MapGenerationData ChannelData(MapGenerationData data)
    {
        var straight = Math.Max(data.TechnicalShape.ChannelStraightApexLengthM, 2 * AlongReach(data));
        return data with { TechnicalShape = data.TechnicalShape with { ChannelStraightApexLengthM = straight } };
    }

    public static StartPond Build(ValleyAxis axis, MapGenerationData data, bool outerIsPositive)
    {
        var shape = data.TechnicalShape;
        var radius = data.Landforms.MeanderRadiusM;
        var abscissa = axis.ApexAbscissa + shape.PondApexDistanceM;
        var side = outerIsPositive ? 1 : -1;
        var centre = axis.PointAt(abscissa, side * shape.PondCentreAxisDistanceM);
        var outward = Direction(axis.PointAt(abscissa), axis.PointAt(abscissa, side));
        var downstream = Direction(axis.PointAt(abscissa - SampleM), axis.PointAt(abscissa + SampleM));

        var half = shape.PondApertureDeg * Math.PI / 360;
        var points = new MapPoint[(int)Math.Ceiling(2 * half * radius / SampleM) + 1];
        for (var i = 0; i < points.Length; i++)
        {
            // DetMath takes angles from 0 to a full turn: the angle by its size and its side restored.
            var angle = half * ((2.0 * i / (points.Length - 1)) - 1);
            var (cos, sin) = (DetMath.Cos(Math.Abs(angle)), Math.CopySign(DetMath.Sin(Math.Abs(angle)), angle));
            points[i] = new MapPoint(
                centre.X + (radius * ((cos * outward.X) + (sin * downstream.X))),
                centre.Z + (radius * ((cos * outward.Z) + (sin * downstream.Z))));
        }

        // The end nearer the vertex drops straight to the channel, which here runs along the axis.
        var mouth = axis.PointAt(abscissa - (radius * DetMath.Sin(half)));
        return new StartPond(new Polyline(points), centre, mouth, data);
    }

    /// <summary>The surface with the pond and its connection cut into it.</summary>
    /// <param name="ground">The height of the channel bed here.</param>
    /// <param name="halfChannel">Half the width of the channel, which is that of the connection.</param>
    public ProfileSample Carve(in ProfileSample surface, MapPoint at, double ground, double halfChannel)
    {
        if (_centre.DistanceTo(at) > _reach)
        {
            return surface;
        }

        var cut = surface;
        if (ground < cut.Height && ToSegment(at, _arc[0], _mouth) <= halfChannel)
        {
            cut = new ProfileSample(ground, ValleyForm.PondConnection, 0);
        }

        var floor = ground - _depth + (Math.Max(ToArc(at) - _halfWidth, 0) * _wallTangent);
        return floor < cut.Height ? new ProfileSample(floor, ValleyForm.Pond, 0) : cut;
    }

    private static double WallTangent(MapGenerationData data)
    {
        var radians = data.TechnicalShape.TargetScarpSlopeDeg * Math.PI / 180;
        return DetMath.Sin(radians) / DetMath.Cos(radians);
    }

    // How far the walls go from the floor of the pond up to the dry bed.
    private static double WallRun(MapGenerationData data) =>
        (data.Landforms.PondDepthM + data.River.ChannelDepthM) / WallTangent(data);

    private static MapPoint Direction(MapPoint from, MapPoint to)
    {
        var length = from.DistanceTo(to);
        return new MapPoint((to.X - from.X) / length, (to.Z - from.Z) / length);
    }

    private static double ToSegment(MapPoint point, MapPoint a, MapPoint b)
    {
        var (dx, dz) = (b.X - a.X, b.Z - a.Z);
        var along = (((point.X - a.X) * dx) + ((point.Z - a.Z) * dz)) / ((dx * dx) + (dz * dz));
        var t = Math.Clamp(along, 0, 1);
        return point.DistanceTo(new MapPoint(a.X + (t * dx), a.Z + (t * dz)));
    }

    private double ToArc(MapPoint point)
    {
        var least = double.MaxValue;
        for (var i = 0; i + 1 < _arc.Count; i++)
        {
            least = Math.Min(least, ToSegment(point, _arc[i], _arc[i + 1]));
        }

        return least;
    }
}
