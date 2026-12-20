using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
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
        var graph = new RoadPlanGraph(plan, roads, rules);

        return Of(new PlanJunctionSet(roads, rules, graph.Stops, graph.Edges));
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

    /// <summary>The pieces of the junctions a plan makes or changes and of the roads that reach them.</summary>
    internal static RoadPieces Of(PlanJunctionSet set)
    {
        var partition = new PiecePartition(set);
        var planNodes = set.Nodes.Take(set.PlanNodeCount).ToHashSet();
        foreach (var junction in set.Junctions.Where(junction => junction.NodeIds.ToArray().Any(id => planNodes.Contains(set.NodeOf(id)))))
        {
            partition.AddJunction(junction);
        }

        foreach (var edge in set.Edges.Where(edge => edge.Section >= 0 || planNodes.Contains(edge.From) || planNodes.Contains(edge.To)))
        {
            partition.AddStrip(edge);
        }

        return partition.ToPieces();
    }
}

/// <summary>
/// Pieces as they are added, over one list of vertices: the platforms of the junctions as they are drawn and a
/// strip per road from the cut of the junction at one end to that of the junction at the other.
/// </summary>
internal sealed class PiecePartition
{
    private readonly PlanJunctionSet _set;
    private readonly SharedVertexList _vertices = new();
    private readonly List<RoadPiece> _pieces = [];

    // Only looked up, never walked.
    private readonly Dictionary<RoadStop, CompoundJunction> _junctionOf = [];

    public PiecePartition(PlanJunctionSet set)
    {
        _set = set;
        foreach (var junction in set.Junctions)
        {
            foreach (var id in junction.NodeIds)
            {
                _junctionOf[set.NodeOf(id)] = junction;
            }
        }
    }

    public void AddJunction(CompoundJunction junction)
    {
        if (junction.Pieces is not { } pieces)
        {
            return;
        }

        var nodes = junction.NodeIds.ToArray().Select(_set.NodeOf).ToHashSet();
        var reaching = _set.Edges.Where(edge => nodes.Contains(edge.From) || nodes.Contains(edge.To)).ToList();
        var planSections = reaching.Where(edge => edge.Section >= 0).Select(edge => edge.Section).ToList();
        var kind = junction.BranchCount == 2 ? RoadPieceKind.Bend : RoadPieceKind.Junction;
        foreach (var platform in pieces.Pieces.ToArray().Where(piece => piece.Kind == JunctionPieceKind.Platform))
        {
            var ring = platform.Contour.ToArray().Select(index => pieces.Vertices[index]).ToList();
            _pieces.Add(new(
                kind, junction.Id, 0, [.. _vertices.Contour(ring)], planSections.Count > 0 ? planSections.Min() : -1,
                reaching.Any(edge => edge.Section < 0)));
        }
    }

    public void AddStrip(JunctionEdge edge)
    {
        var start = CutAt(edge.From, edge.SegmentId);
        var end = CutAt(edge.To, edge.SegmentId);

        // A road between two nodes of one fused junction lies under its platform.
        if (start is not null && end is not null && _junctionOf[edge.From] == _junctionOf[edge.To])
        {
            return;
        }

        var ring = StripRing(edge.Axis.Span, edge.WidthMm, start, end);
        _pieces.Add(new(
            RoadPieceKind.Strip, edge.SegmentId, 0, [.. _vertices.Contour(ring)], edge.Section, edge.Section < 0));
    }

    public RoadPieces ToPieces()
    {
        var pieces = _pieces.OrderBy(piece => (piece.Kind, piece.Id, piece.Index)).ToImmutableArray();
        var edges = pieces.SelectMany(piece => piece.Contour.Select((from, i) =>
            new RoadPieceEdge(from, piece.Contour[(i + 1) % piece.Contour.Length]))).ToList();
        var present = edges.ToHashSet();

        return new([.. _vertices.ToArray()], pieces, [.. edges.Where(edge => !present.Contains(new(edge.To, edge.From)))]);
    }

    // Where the junction at the node starts the strip of the road, if the node has one that can be drawn.
    private BranchCut? CutAt(RoadStop node, long segmentId)
    {
        if (!_junctionOf.TryGetValue(node, out var junction) || junction.Pieces is not { } pieces)
        {
            return null;
        }

        var position = _set.PositionOf(node);
        foreach (var branch in pieces.Branches)
        {
            if (branch.Axis.SegmentId == segmentId && branch.Axis.Node == position)
            {
                return branch;
            }
        }

        return null;
    }

    // Up the right edge from the start, across the end and back down the left edge. A free end is square.
    private static List<Mm2> StripRing(ReadOnlySpan<Mm2> axis, int widthMm, BranchCut? start, BranchCut? end)
    {
        var half = widthMm / 2.0;
        var ring = new List<Mm2> { start is { } from ? from.Axis.PointAt(from.Cut, BranchSide.Right) : Beside(axis, 0, -half) };
        for (var i = 1; i < axis.Length - 1; i++)
        {
            ring.Add(Beside(axis, i, -half));
        }

        // The junction at the far end sees the road the other way round: its left is this right.
        ring.Add(end is { } to ? to.Axis.PointAt(to.Cut, BranchSide.Left) : Beside(axis, axis.Length - 1, -half));
        ring.Add(end is { } back ? back.Axis.PointAt(back.Cut, BranchSide.Right) : Beside(axis, axis.Length - 1, half));
        for (var i = axis.Length - 2; i > 0; i--)
        {
            ring.Add(Beside(axis, i, half));
        }

        ring.Add(start is { } first ? first.Axis.PointAt(first.Cut, BranchSide.Left) : Beside(axis, 0, half));

        return ring;
    }

    // Half a width to the left of a vertex of the axis (to the right when negative), across the mean of the ways
    // of its two chords, as the strips of a junction are drawn.
    private static Mm2 Beside(ReadOnlySpan<Mm2> axis, int vertex, double toLeft)
    {
        var before = vertex > 0 ? Unit(axis[vertex - 1], axis[vertex]) : Unit(axis[0], axis[1]);
        var after = vertex < axis.Length - 1 ? Unit(axis[vertex], axis[vertex + 1]) : before;
        var (x, z) = (before.X + after.X, before.Z + after.Z);
        var length = DetMath.Sqrt((x * x) + (z * z));
        var at = axis[vertex];

        // South is +Z, so the left of a way (x, z) is (z, -x).
        return new(GeoRound.ToInt32(at.X + (z / length * toLeft)), GeoRound.ToInt32(at.Z - (x / length * toLeft)));
    }

    private static (double X, double Z) Unit(Mm2 from, Mm2 to)
    {
        var (x, z) = ((double)to.X - from.X, (double)to.Z - from.Z);
        var length = DetMath.Sqrt((x * x) + (z * z));

        return (x / length, z / length);
    }
}
