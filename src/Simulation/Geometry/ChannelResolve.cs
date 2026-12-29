using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Geometry;

public static partial class GridResolve
{
    /// <summary>
    /// E2 over a canonical stroke (ADR-0020 D2): the faces of the grid it crosses, each with its share of the
    /// length. The length T is the sum of the chords of the polyline, each rounded once; face k of n gets
    /// floor(T (k + 1) / n) - floor(T k / n), so the shares add up to T.
    /// </summary>
    /// <remarks>Linear in the vertices of the polyline plus the faces it crosses.</remarks>
    public static ChannelChain ResolveChannel(Stroke stroke, int cellsX, int cellsZ, IFaceReader faces)
    {
        var polyline = PolylineOf(stroke);
        if (!polyline.TrueForAll(vertex => IsInsideMap(vertex, cellsX, cellsZ)))
        {
            return new ChannelChain([], 0, ChannelFault.OutsideMap);
        }

        var length = LengthOf(polyline);
        var walker = new ChannelWalker(cellsX);
        for (var i = 1; i < polyline.Count; i++)
        {
            walker.AddSegment(polyline[i - 1], polyline[i]);
        }

        return walker.Repeated is { } repeated
            ? Faulty(length, ChannelFault.FaceHasChannel, repeated)
            : ShareLength(walker.Faces, length, faces);
    }

    /// <summary>The share of a length of piece <paramref name="index"/> of <paramref name="count"/>, in whole
    /// millimetres: the shares add up to the length (ADR-0020 D2).</summary>
    // The product does not fit in 32 bits.
    internal static long ShareOfLength(int lengthMm, int index, int count) =>
        ((long)lengthMm * (index + 1) / count) - ((long)lengthMm * index / count);

    private static ChannelChain ShareLength(IReadOnlyList<FaceIndex> crossed, int length, IFaceReader reader)
    {
        foreach (var face in crossed)
        {
            var fault = reader.UseOf(face) switch
            {
                FaceUse.Channel => ChannelFault.FaceHasChannel,
                FaceUse.Occupied => ChannelFault.FaceOccupied,
                _ => ChannelFault.None,
            };
            if (fault != ChannelFault.None)
            {
                return Faulty(length, fault, face);
            }
        }

        var shared = new ResolvedFace[crossed.Count];
        for (var k = 0; k < shared.Length; k++)
        {
            var share = ShareOfLength(length, k, shared.Length);
            if (share > ushort.MaxValue)
            {
                return Faulty(length, ChannelFault.FaceTooLong, crossed[k]);
            }

            shared[k] = new ResolvedFace(crossed[k], (ushort)share);
        }

        return new ChannelChain(shared, length);
    }

    private static ChannelChain Faulty(int length, ChannelFault fault, FaceIndex face) => new([], length, fault, face);

    private static bool IsInsideMap(Mm2 vertex, int cellsX, int cellsZ) =>
        vertex.X >= 0 && vertex.Z >= 0 && vertex.X < (long)cellsX * CellSizeMm && vertex.Z < (long)cellsZ * CellSizeMm;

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

    /// <summary>The cell the chain of a polyline starts from. A vertex on a grid line belongs to the cell the line
    /// leaves by, as in <see cref="ChannelWalker"/>.</summary>
    /// <param name="polyline">Inside the map and with a length.</param>
    internal static CellIndex StartCellOf(List<Mm2> polyline, int cellsX)
    {
        var from = polyline[0];
        var to = polyline.Find(vertex => vertex != from);

        return new CellIndex((LeadingCell(from.Z, to.Z) * cellsX) + LeadingCell(from.X, to.X));
    }

    private static int LeadingCell(int from, int to) => (to < from ? from - 1 : from) / CellSizeMm;

    private static int LengthOf(List<Mm2> polyline)
    {
        var length = 0;
        for (var i = 1; i < polyline.Count; i++)
        {
            double dx = polyline[i].X - polyline[i - 1].X;
            double dz = polyline[i].Z - polyline[i - 1].Z;
            length += GeoRound.ToInt32(DetMath.Sqrt((dx * dx) + (dz * dz)));
        }

        return length;
    }
}
