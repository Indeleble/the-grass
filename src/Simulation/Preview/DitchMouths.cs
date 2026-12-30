using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>A run of the faces of a trace that stays on land but for the face of each mouth.</summary>
public readonly record struct DitchStretch(int FirstFace, int FaceCount, bool OpensAtStart, bool OpensAtEnd);

/// <summary>A stretch as a stroke of its own.</summary>
/// <param name="FirstPrimitive">Of the trace it was cut from, as is <paramref name="LastPrimitive"/>.</param>
public sealed record DitchPiece(Stroke Stroke, int FirstPrimitive, int LastPrimitive);

/// <summary>Where a trace stops at the shore of a hole (rule 32 of the trace tools).</summary>
public static class DitchMouths
{
    public static IReadOnlyList<DitchStretch> Split(
        IReadOnlyList<CellIndex> chain, IReadOnlySet<CellIndex> candidates, Func<CellIndex, int> surface) =>
        throw new NotImplementedException();

    public static DitchPiece? Cut(
        Stroke stroke, IReadOnlyList<FaceIndex> faces, DitchStretch stretch, GridShape shape, int minRadiusMm) =>
        throw new NotImplementedException();
}
