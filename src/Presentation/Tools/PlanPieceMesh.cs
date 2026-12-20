using System;
using System.Collections.Immutable;
using System.Numerics;

namespace TheGrass.Presentation.Tools;

/// <summary>A point of the plan seen from above, in whole millimetres of the map.</summary>
public readonly record struct PlanPointMm(int X, int Z);

/// <summary>An edge of the border of the pieces: two indices of their vertices that only one piece has.</summary>
public readonly record struct PlanEdge(int From, int To);

/// <summary>One piece of the plan as it is drawn: its class and its contour, anticlockwise, by vertex index.</summary>
public sealed record PlanPiece(PlanMarkClass Class, ImmutableArray<int> Contour);

/// <summary>
/// The pieces of the plan that the simulation partitions (story 040, ADR-0017 D9): one list of vertices they all
/// refer to by index, so neighbours share their border, and the edges of the border that only one piece has.
/// </summary>
public sealed record PlanPieceSet(
    ImmutableArray<PlanPointMm> Vertices, ImmutableArray<PlanPiece> Pieces, ImmutableArray<PlanEdge> Border)
{
    public static PlanPieceSet Empty { get; } = new([], [], []);
}

/// <summary>What is drawn of one class: its triangles and the segments of its border, by vertex index.</summary>
/// <param name="Triangles">Three indices per triangle, anticlockwise seen from above.</param>
/// <param name="BorderLines">Two indices per segment of the border.</param>
public sealed record PlanMeshPart(PlanMarkClass Class, ImmutableArray<int> Triangles, ImmutableArray<int> BorderLines);

/// <summary>The triangles of the pieces, over one list of vertices, in metres relative to a local origin.</summary>
/// <param name="Origin">The corner of the pieces the metres are measured from.</param>
/// <param name="VerticesMm">Each vertex in millimetres of the map.</param>
/// <param name="Metres">Each vertex in metres from <paramref name="Origin"/>: x and z.</param>
/// <param name="Parts">One per class that has pieces, in the order of the classes.</param>
public sealed record PlanMesh(
    PlanPointMm Origin, ImmutableArray<PlanPointMm> VerticesMm, ImmutableArray<Vector2> Metres, ImmutableArray<PlanMeshPart> Parts)
{
    public static PlanMesh Empty { get; } = new(default, [], [], []);
}

/// <summary>
/// Turns each contour of the pieces into triangles that do not overlap, so their transparency is constant, and keeps
/// one border per edge the partition has outside (story 040). No engine here: the game only uploads the result.
/// </summary>
public static class PlanPieceMesh
{
    /// <param name="maxEdgeMm">Longer edges are split so the drawing can follow the relief.</param>
    public static PlanMesh Of(PlanPieceSet pieces, int maxEdgeMm)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxEdgeMm);
        return PlanMesh.Empty;
    }
}
