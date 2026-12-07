using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>The polyline of an arc, by successive halving (ADR-0016 D3).</summary>
public static class ArcSampling
{
    public static int ChordCount(Mm2 start, Mm2 end, int sagittaMm) => throw new NotImplementedException();

    public static int WriteVertices(Mm2 start, Mm2 end, int sagittaMm, Span<Mm2> vertices) =>
        throw new NotImplementedException();

    public static int CountPointsAtSpacing(ReadOnlySpan<Mm2> polyline, int spacingMm) =>
        throw new NotImplementedException();

    public static int WritePointsAtSpacing(ReadOnlySpan<Mm2> polyline, int spacingMm, Span<Mm2> points) =>
        throw new NotImplementedException();
}
