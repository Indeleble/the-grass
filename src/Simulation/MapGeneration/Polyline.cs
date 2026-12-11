using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>A point of the map plane, in metres from the fixed corner.</summary>
internal readonly record struct MapPoint(double X, double Z)
{
    public double DistanceTo(MapPoint other)
    {
        var (dx, dz) = (other.X - X, other.Z - Z);
        return DetMath.Sqrt((dx * dx) + (dz * dz));
    }
}

/// <summary>An ordered axis, from upstream down (rule 2 of the specification).</summary>
internal sealed class Polyline
{
    private readonly MapPoint[] _points;
    private readonly double[] _arcLengths;

    public Polyline(MapPoint[] points)
    {
        _points = points;
        _arcLengths = new double[points.Length];
        for (var i = 1; i < points.Length; i++)
        {
            _arcLengths[i] = _arcLengths[i - 1] + points[i - 1].DistanceTo(points[i]);
        }
    }

    public int Count => _points.Length;

    public double Length => _arcLengths[^1];

    public MapPoint this[int index] => _points[index];

    public double ArcLengthAt(int index) => _arcLengths[index];

    /// <summary>How far a point is from a segment, and where along it, from 0 to 1, its nearest point is.</summary>
    public static (double Distance, double Fraction) ToSegment(MapPoint point, MapPoint a, MapPoint b)
    {
        var (dx, dz) = (b.X - a.X, b.Z - a.Z);
        var along = (((point.X - a.X) * dx) + ((point.Z - a.Z) * dz)) / ((dx * dx) + (dz * dz));
        var t = Math.Clamp(along, 0, 1);
        return (point.DistanceTo(new MapPoint(a.X + (t * dx), a.Z + (t * dz))), t);
    }

    /// <summary>How far a point is from the line, looking at every segment: for short lines.</summary>
    public double DistanceTo(MapPoint point)
    {
        var least = double.MaxValue;
        for (var i = 0; i + 1 < Count; i++)
        {
            least = Math.Min(least, ToSegment(point, _points[i], _points[i + 1]).Distance);
        }

        return least;
    }

    /// <summary>The segment that holds a distance along the line, and how far into it, from 0 to 1.</summary>
    public (int Segment, double Fraction) Locate(double arcLength)
    {
        var found = Array.BinarySearch(_arcLengths, arcLength);
        var segment = Math.Clamp(found >= 0 ? found : ~found - 1, 0, Count - 2);
        var span = _arcLengths[segment + 1] - _arcLengths[segment];
        return (segment, span == 0 ? 0 : Math.Clamp((arcLength - _arcLengths[segment]) / span, 0, 1));
    }
}
