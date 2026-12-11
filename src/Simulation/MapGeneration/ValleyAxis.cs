using System;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The smooth axis of the valley, the reference of its bands (ADR-0009 D2).</summary>
internal sealed class ValleyAxis
{
    public Polyline Line => throw new NotImplementedException();

    public double ApexAbscissa => throw new NotImplementedException();

    public MapPoint PointAt(double abscissa) => throw new NotImplementedException();
}
