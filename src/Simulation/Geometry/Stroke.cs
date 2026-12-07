using System;

namespace TheGrass.Simulation.Geometry;

public readonly record struct StrokePoint(Mm2 Position, Anchor Anchor = default, int? HeightTenthMm = null);

public sealed class Stroke
{
    public Stroke(ReadOnlySpan<StrokePoint> points, ReadOnlySpan<Primitive> primitives) =>
        throw new NotImplementedException();

    public ReadOnlySpan<StrokePoint> Points => throw new NotImplementedException();

    public ReadOnlySpan<Primitive> Primitives => throw new NotImplementedException();
}
