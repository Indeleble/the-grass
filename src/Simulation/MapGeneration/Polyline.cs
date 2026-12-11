using System;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>A point of the map plane, in metres from the fixed corner.</summary>
internal readonly record struct MapPoint(double X, double Z);

/// <summary>An ordered axis, from upstream down (rule 2 of the specification).</summary>
internal sealed class Polyline
{
    public Polyline(MapPoint[] points) => throw new NotImplementedException(points.Length.ToString(null, null));

    public int Count => throw new NotImplementedException();

    public double Length => throw new NotImplementedException();

    public MapPoint this[int index] => throw new NotImplementedException();

    public double ArcLengthAt(int index) => throw new NotImplementedException();
}
