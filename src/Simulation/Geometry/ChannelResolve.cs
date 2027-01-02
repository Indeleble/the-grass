using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Geometry;

public static partial class GridResolve
{
    /// <summary>The faces of the grid a canonical stroke crosses: <see cref="ChannelResolve.ResolveChannel"/>.
    /// </summary>
    public static ChannelChain ResolveChannel(Stroke stroke, int cellsX, int cellsZ, IFaceReader faces) =>
        ChannelResolve.ResolveChannel(stroke, cellsX, cellsZ, faces);

    /// <summary>The share of a length of piece <paramref name="index"/> of <paramref name="count"/>, in whole
    /// millimetres: the shares add up to the length (ADR-0020 D2).</summary>
    // The product does not fit in 32 bits.
    internal static long ShareOfLength(int lengthMm, int index, int count) =>
        ((long)lengthMm * (index + 1) / count) - ((long)lengthMm * index / count);

    // Straight parts give their two ends; arcs give the vertices of their halving. The view follows the same line.
    internal static List<Mm2> PolylineOf(Stroke stroke)
    {
        var points = stroke.Points;
        var polyline = new List<Mm2> { points[0].Position };
        for (var i = 0; i < stroke.Primitives.Length; i++)
        {
            var (start, end) = (points[i].Position, points[i + 1].Position);
            var sagitta = stroke.Primitives[i].SagittaMm;
            var vertices = new Mm2[ArcSampling.ChordCount(start, end, sagitta) + 1];
            ArcSampling.WriteVertices(start, end, sagitta, vertices);
            polyline.AddRange(vertices.AsSpan(1));
        }

        return polyline;
    }
}
