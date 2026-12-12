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
        var arc = AbandonedMeanders.Arc(
            axis,
            abscissa,
            outerIsPositive ? 1 : -1,
            new ArcShape(shape.PondCentreAxisDistanceM, radius, shape.PondApertureDeg));

        // The end nearer the vertex drops straight to the channel, which here runs along the axis.
        var mouth = axis.PointAt(abscissa - (radius * DetMath.Sin(shape.PondApertureDeg * Math.PI / 360)));
        return new StartPond(arc.Line, arc.Centre, mouth, data);
    }

    /// <summary>How far from the axis of the connection, which runs from the arc to the channel.</summary>
    public double ConnectionDistance(MapPoint at) => Polyline.ToSegment(at, _arc[0], _mouth).Distance;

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
        if (ground < cut.Height && ConnectionDistance(at) <= halfChannel)
        {
            cut = new ProfileSample(ground, ValleyForm.PondConnection, 0);
        }

        var floor = ground - _depth + (Math.Max(_arc.DistanceTo(at) - _halfWidth, 0) * _wallTangent);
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
}
