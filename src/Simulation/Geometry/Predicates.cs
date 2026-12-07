using System;

namespace TheGrass.Simulation.Geometry;

public enum PointLocation
{
    Outside,
    OnBoundary,
    Inside,
}

public static class Predicates
{
    public static int Orientation(Mm2 first, Mm2 second, Mm2 third) => throw new NotImplementedException();

    public static int Side(Mm2 start, Mm2 end, Mm2 point) => throw new NotImplementedException();

    public static PointLocation Locate(Mm2 point, ReadOnlySpan<Mm2> polygon) => throw new NotImplementedException();

    public static int CompareAngularOrder(Mm2 node, Mm2 first, Mm2 second) => throw new NotImplementedException();
}
