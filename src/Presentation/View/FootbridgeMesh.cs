using System;
using System.Collections.Immutable;
using System.Numerics;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>The sizes of a drawn footbridge, which the game reads from data/.</summary>
/// <param name="DeckThicknessMm">From the top of the deck down to its underside.</param>
/// <param name="PierSideMm">The side of the square of a pillar.</param>
public readonly record struct FootbridgeShape(int DeckThicknessMm, int PierSideMm);

/// <summary>The mesh of one footbridge, in metres of the map with y up.</summary>
/// <param name="Vertices">Four per face, so that each face has its own normal.</param>
/// <param name="Triangles">Three indices per triangle, anticlockwise seen from outside.</param>
public sealed record FootbridgeSectionMesh(long SectionId, ImmutableArray<Vector3> Vertices, ImmutableArray<int> Triangles);

/// <summary>The decks and pillars of the built footbridges of a published network (roads rule 9).</summary>
public static class FootbridgeMesh
{
    public static ImmutableArray<FootbridgeSectionMesh> Of(
        PublishedRoadNetwork network, int footbridgeTypeId, FootbridgeShape shape, Func<WorldPoint, float> groundHeightM) =>
        throw new NotImplementedException($"{network} {footbridgeTypeId} {shape} {groundHeightM}");
}
