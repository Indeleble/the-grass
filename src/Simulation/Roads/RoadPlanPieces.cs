using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>What a piece of a roads plan or of the network is (ADR-0016 D4). Exported: never renumbered.</summary>
public enum RoadPieceKind : byte
{
    /// <summary>The strip of a section between the pieces at its two ends.</summary>
    Strip = 0,

    /// <summary>The platform of a junction of three or more branches, fused or not (U2).</summary>
    Junction = 1,

    /// <summary>A node of two branches: a bend or a change of width.</summary>
    Bend = 2,

    /// <summary>The strip of a footbridge, which has no platform of its own (roads rule 9).</summary>
    Footbridge = 3,
}

/// <summary>An edge of the border of a partition: two indices of its vertices that only one piece has.</summary>
public readonly record struct RoadPieceEdge(int From, int To);

/// <summary>One polygon of a partition, which refers to the shared vertices by index.</summary>
/// <param name="Id">The node of a junction (the lowest of a fused one); the section of a strip or a bend.</param>
/// <param name="Index">Which of the strips or bends of its section it is, from its start; zero for a junction.</param>
/// <param name="Contour">Anticlockwise from its lowest vertex by (z, x).</param>
/// <param name="Section">The section of the plan it belongs to (the first one for a junction), or -1.</param>
/// <param name="ChangesExisting">It is or takes part of a road of the network the plan changes (ADR-0017 D9).</param>
public sealed record RoadPiece(
    RoadPieceKind Kind, long Id, int Index, ImmutableArray<int> Contour, int Section, bool ChangesExisting);

/// <summary>
/// The pieces of a plan or of part of the network as a partition: one list of vertices that every piece refers
/// to by index, so neighbours share their common border by construction (ADR-0016 D4). Only the plan seen from
/// above: the vertices carry no height.
/// </summary>
/// <param name="Pieces">Sorted by kind, identifier and index.</param>
/// <param name="Border">The edges that only one piece has, in the order the pieces list them.</param>
public sealed record RoadPieces(
    ImmutableArray<Mm2> Vertices, ImmutableArray<RoadPiece> Pieces, ImmutableArray<RoadPieceEdge> Border)
{
    /// <summary>The empty partition.</summary>
    public static RoadPieces Empty { get; } = new([], [], []);

    /// <summary>
    /// The hash of the canonical topology and geometry of the pieces of all the parts, without identifiers and
    /// with the positions quantised to the tolerance (pruebas.md I7). A piece several parts list counts once.
    /// </summary>
    public static ulong CanonicalHash(int toleranceMm, IEnumerable<RoadPieces> parts)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(toleranceMm);
        ArgumentNullException.ThrowIfNull(parts);

        return 0;
    }
}

/// <summary>
/// The partition of a roads plan into the strips of its sections, the platforms of its junctions and its bends
/// (ADR-0016 D4 and D6), the same function the evaluator takes its junctions from (D8). Pure.
/// </summary>
public static class RoadPlanPieces
{
    /// <summary>The pieces of the plan, with the junctions and parts of the roads of the network it changes.</summary>
    public static RoadPieces Of(RoadPlan plan, IRoadNetworkReader roads, IRoadRulesReader rules)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(roads);
        ArgumentNullException.ThrowIfNull(rules);

        return RoadPieces.Empty;
    }

    /// <summary>
    /// The pieces of some sections of the network and of the junctions at their ends, each one whole with all its
    /// branches, under the identifiers of the network.
    /// </summary>
    public static RoadPieces OfNetwork(
        IRoadNetworkReader roads, IReadOnlyList<RoadSectionId> sections, IRoadRulesReader rules)
    {
        ArgumentNullException.ThrowIfNull(roads);
        ArgumentNullException.ThrowIfNull(sections);
        ArgumentNullException.ThrowIfNull(rules);

        return RoadPieces.Empty;
    }
}
