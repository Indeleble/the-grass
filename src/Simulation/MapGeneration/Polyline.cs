using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>A point of the map plane, in metres from the fixed corner.</summary>
internal readonly record struct MapPoint(double X, double Z)
{
    public double DistanceTo(MapPoint other) => DetMath.Sqrt(SquaredDistanceTo(other));

    public double SquaredDistanceTo(MapPoint other)
    {
        var (dx, dz) = (other.X - X, other.Z - Z);
        return (dx * dx) + (dz * dz);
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

    /// <summary>The segment that holds a distance along the line, and how far into it, from 0 to 1.</summary>
    public (int Segment, double Fraction) Locate(double arcLength)
    {
        var found = Array.BinarySearch(_arcLengths, arcLength);
        var segment = Math.Clamp(found >= 0 ? found : ~found - 1, 0, Count - 2);
        var span = _arcLengths[segment + 1] - _arcLengths[segment];
        return (segment, span == 0 ? 0 : Math.Clamp((arcLength - _arcLengths[segment]) / span, 0, 1));
    }
}
