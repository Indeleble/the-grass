using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;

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
/// <param name="Index">
/// Which of the strips of its section it is, from zero at its start, or of the bends of its stroke, from one; zero
/// for a junction or a node of two branches.
/// </param>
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

        // Only looked up, never walked.
        var listed = new HashSet<(RoadPieceKind, long, int)>();
        var canonical = new List<(RoadPieceKind Kind, long[] Positions)>();
        foreach (var part in parts)
        {
            foreach (var piece in part.Pieces.Where(piece => listed.Add((piece.Kind, piece.Id, piece.Index))))
            {
                var positions = piece.Contour.SelectMany(index => new[] { part.Vertices[index].X, part.Vertices[index].Z });
                canonical.Add((piece.Kind, [.. positions.Select(coordinate => Quantised(coordinate, toleranceMm))]));
            }
        }

        canonical.Sort(static (first, second) => first.Kind != second.Kind
            ? first.Kind.CompareTo(second.Kind)
            : first.Positions.AsSpan().SequenceCompareTo(second.Positions));

        return Hash(canonical);
    }

    private static ulong Hash(List<(RoadPieceKind Kind, long[] Positions)> canonical)
    {
        var writer = new CanonicalWriter();
        writer.WriteCount(canonical.Count);
        foreach (var (kind, positions) in canonical)
        {
            writer.Write((byte)kind);
            writer.WriteCount(positions.Length);
            foreach (var coordinate in positions)
            {
                writer.Write(coordinate);
            }
        }

        return writer.ComputeHash();
    }

    // To the nearest multiple of the tolerance, half way up.
    private static long Quantised(int coordinate, int toleranceMm) =>
        (long)Math.Floor((coordinate + (toleranceMm / 2.0)) / toleranceMm);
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

        return Of(new PlanJunctionSet(roads, rules, graph.Stops, graph.Edges), graph.Plan.Sections, graph.RingEdges);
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

        // Their ends are joined as a plan joins existing nodes: every road at them, and at the nodes a junction
        // there may fuse with, comes in whole. Only looked up, never walked.
        var asked = sections.Select(id => id.Value).ToHashSet();
        var ends = sections.Select(roads.Section)
            .SelectMany(section => new[] { section.Start, section.End })
            .Select(node => new RoadStop(RoadStopKind.ExistingNode, default, node.Value, null, false))
            .ToList();
        var set = new PlanJunctionSet(roads, rules, ends, []);

        return Partition(new PiecePartition(set, [], marksExisting: false), edge => asked.Contains(edge.ExistingId), []);
    }

    /// <summary>The pieces of the junctions a plan makes or changes and of the roads that reach them.</summary>
    /// <param name="rings">The pieces of the plan with a ring of fewer than three nodes, drawn outside every junction.</param>
    internal static RoadPieces Of(
        PlanJunctionSet set, IReadOnlyList<RoadPlanSection> planSections, IReadOnlyList<PlanEdge>? rings = null) =>
        Partition(new PiecePartition(set, planSections, marksExisting: true), edge => edge.Section >= 0, rings ?? []);

    // The junctions with a node of the plan, the roads it asks for and the roads of the network that reach a node
    // of the plan or of a junction fused with one, whose cut changes with it (ADR-0017 D9).
    private static RoadPieces Partition(
        PiecePartition partition, Func<JunctionEdge, bool> isAsked, IReadOnlyList<PlanEdge> rings)
    {
        var set = partition.Set;

        // Only looked up, never walked.
        var planNodes = set.Nodes.Take(set.PlanNodeCount).ToHashSet();
        var changed = new HashSet<RoadStop>(planNodes);
        foreach (var junction in set.Junctions.Where(junction => junction.NodeIds.ToArray().Any(id => planNodes.Contains(set.NodeOf(id)))))
        {
            partition.AddJunction(junction);
            changed.UnionWith(junction.NodeIds.ToArray().Select(set.NodeOf));
        }

        foreach (var edge in set.Edges.Where(edge => isAsked(edge) || (edge.Section < 0 && partition.MarksExisting
            && (changed.Contains(edge.From) || changed.Contains(edge.To)))))
        {
            partition.AddStrip(edge);
        }

        // No junction has them as a branch, so both their ends are square (as a TooSharp one), and their ids
        // follow those of the roads of the set.
        for (var k = 0; k < rings.Count; k++)
        {
            var ring = rings[k];
            partition.AddStrip(
                new(CompoundJunction.ProvisionalId(set.Edges.Count + k), ring.From, ring.To, ring.Axis, ring.WidthMm, ring.Section, 0),
                isOfARing: true);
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
    // Technical values: the two branches of a bend, towards the start of its road and towards its end.
    private const long BehindABend = 0;
    private const long AheadOfABend = 1;

    // Technical values: a vertex of an arc lies between two of its chords; the three of them are rounded to the
    // millimetre, which moves it off their line by up to √2 mm.
    private const int ChordsOfAnArcVertex = 2;
    private const int RoundingOfThreePointsMm = 2;

    private readonly PlanJunctionSet _set;
    private readonly IReadOnlyList<RoadPlanSection> _planSections;
    private readonly SharedVertexList _vertices = new();
    private readonly List<RoadPiece> _pieces = [];

    // Only looked up, never walked.
    private readonly Dictionary<RoadStop, CompoundJunction> _junctionOf = [];

    /// <param name="planSections">The sections of the plan, whose strokes say where they bend.</param>
    /// <param name="marksExisting">For a plan: what it takes of the network is marked as a change to it.</param>
    public PiecePartition(PlanJunctionSet set, IReadOnlyList<RoadPlanSection> planSections, bool marksExisting)
    {
        _set = set;
        _planSections = planSections;
        MarksExisting = marksExisting;
        foreach (var junction in set.Junctions)
        {
            foreach (var id in junction.NodeIds)
            {
                _junctionOf[set.NodeOf(id)] = junction;
            }
        }
    }

    public PlanJunctionSet Set => _set;

    public bool MarksExisting { get; }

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
                MarksExisting && reaching.Any(edge => edge.Section < 0)));
        }
    }

    /// <summary>
    /// The strips of a road and the bends of its stroke between them: a point of the stroke where two of its
    /// lines or arcs meet is a node of two branches (CA-H038-3).
    /// </summary>
    /// <param name="isOfARing">A piece with a ring of fewer than three nodes is never under a platform.</param>
    public void AddStrip(JunctionEdge edge, bool isOfARing = false)
    {
        var axis = edge.Axis.ToArray();
        var (at, bends) = SplitsOf(edge, axis, isOfARing);
        DropBendsThatDoNotFit(edge, axis, at, bends);
        AddBendPlatforms(edge, bends);
        if (at.Count == 0 && !isOfARing && IsUnderOnePlatform(edge))
        {
            return;
        }

        AddStrips(edge, axis, at, bends);
    }

    // A part whose ring is still not simple with its bends gone (the cut of a node, a turn of a few millimetres) is
    // cut square at its middle vertex, with no bend there. A single chord is drawn square: always a rectangle.
    private void AddStrips(JunctionEdge edge, Mm2[] axis, List<int> at, List<Bend?> bends)
    {
        var part = 0;
        while (part <= at.Count)
        {
            var (points, start, end) = PartOf(edge, axis, at, bends, part);
            var ring = SimpleStripRing(points.Span, edge.WidthMm, start, end);
            if (ring is null && points.Length > 2)
            {
                // The first of the two halves is looked at again.
                at.Insert(part, (part == 0 ? 0 : at[part - 1]) + MiddleOf(points.Span));
                bends.Insert(part, null);
                continue;
            }

            ring ??= StripRing(points.Span, edge.WidthMm, null, null, marginMm: 0);
            _pieces.Add(new(KindOf(edge), edge.SegmentId, part, [.. _vertices.Contour(ring)], edge.Section, MarksExisting && edge.Section < 0));
            part++;
        }
    }

    // Of two middle vertices the lower one by (z, x), so that the cut does not hang on the way the road is walked.
    private static int MiddleOf(ReadOnlySpan<Mm2> axis)
    {
        var (low, high) = ((axis.Length - 1) / 2, axis.Length / 2);

        return (axis[low].Z, axis[low].X).CompareTo((axis[high].Z, axis[high].X)) <= 0 ? low : high;
    }

    // The axis of a part between two cuts, with where each of its ends is cut.
    private (ReadOnlyMemory<Mm2> Axis, StripEnd? Start, StripEnd? End) PartOf(
        JunctionEdge edge, Mm2[] axis, List<int> at, List<Bend?> bends, int part)
    {
        var from = part == 0 ? 0 : at[part - 1];
        var to = part < at.Count ? at[part] : axis.Length - 1;
        var start = part == 0 ? CutAt(edge.From, edge.SegmentId) : StripEnd.Of(BranchOf(bends[part - 1]?.Drawn, AheadOfABend));
        var end = part == at.Count ? CutAt(edge.To, edge.SegmentId) : StripEnd.Of(BranchOf(bends[part]?.Drawn, BehindABend));

        return (axis.AsMemory(from, to - from + 1), start, end);
    }

    // Two cuts that do not fit in a part would turn its strip inside out: the bends at both ends of such a part are
    // not drawn, and the strips are cut square there (CA-H068-1). Every part is looked at before any bend is
    // dropped, so that the result does not hang on the way the road is walked.
    private void DropBendsThatDoNotFit(JunctionEdge edge, Mm2[] axis, List<int> at, List<Bend?> bends)
    {
        var misfits = Enumerable.Range(0, at.Count + 1).Where(part =>
        {
            var (points, start, end) = PartOf(edge, axis, at, bends, part);

            return SimpleStripRing(points.Span, edge.WidthMm, start, end) is null;
        }).ToList();
        foreach (var cut in misfits.SelectMany(part => new[] { part - 1, part }).Where(cut => cut >= 0 && cut < bends.Count))
        {
            bends[cut] = null;
        }
    }

    // The ring of a strip if it is simple and anticlockwise, with every vertex past its cuts or else without those
    // beside a cut whose edge falls behind it; null when neither is.
    private static List<Mm2>? SimpleStripRing(ReadOnlySpan<Mm2> axis, int widthMm, StripEnd? start, StripEnd? end)
    {
        var ring = StripRing(axis, widthMm, start, end, marginMm: 0);
        if (IsSimple(ring))
        {
            return ring;
        }

        // Farther than half a width from a cut an edge of the strip cannot fall behind it.
        ring = StripRing(axis, widthMm, start, end, marginMm: widthMm / 2.0);

        return IsSimple(ring) ? ring : null;
    }

    private static bool IsSimple(List<Mm2> ring)
    {
        var vertices = new SharedVertexList();
        var contour = vertices.Contour(ring);

        return JunctionOverlap.IsPartition(vertices.ToArray(), [contour]);
    }

    private void AddBendPlatforms(JunctionEdge edge, List<Bend?> bends)
    {
        foreach (var bend in bends)
        {
            if (bend is not { Drawn: { } drawn, Ordinal: var ordinal })
            {
                continue;
            }

            foreach (var platform in drawn.Pieces.ToArray().Where(piece => piece.Kind == JunctionPieceKind.Platform))
            {
                var ring = platform.Contour.ToArray().Select(index => drawn.Vertices[index]).ToList();
                _pieces.Add(new(
                    RoadPieceKind.Bend, edge.SegmentId, ordinal, [.. _vertices.Contour(ring)], edge.Section, MarksExisting && edge.Section < 0));
            }
        }
    }

    // The vertices of the axis where its strip is cut, with the bend drawn at each one.
    private (List<int> At, List<Bend?> Bends) SplitsOf(JunctionEdge edge, Mm2[] axis, bool isOfARing)
    {
        var at = BendsOf(edge, axis);

        // Bends are numbered from one along their road, so that none takes the place of a node of two branches.
        var bends = at.Select((vertex, i) => (Bend?)new Bend(BendAt(edge, axis, vertex), i + 1)).ToList();
        if (isOfARing && at.Count == 0 && axis.Length > 2)
        {
            // A ring comes back to where it starts: as one strip square at both ends, on one node or on two close
            // together, it would cross itself there. It is cut square in two at its middle vertex, with no bend
            // between the halves.
            at.Add(axis.Length / 2);
            bends.Add(null);
        }

        CutWhereItPassesBesideItself(axis, edge.WidthMm, at, bends);

        return (at, bends);
    }

    // [PREGUNTA: aplicada la recomendada] A part whose axis comes back within its width of itself would have a
    // ring that is not simple: it is cut square between the two places, with no bend there, until no part does.
    // The parts overlap, which is accepted: the evaluator rejects the plan with self_overlap (CA-H065a-1).
    private static void CutWhereItPassesBesideItself(Mm2[] axis, int widthMm, List<int> at, List<Bend?> bends)
    {
        var part = 0;
        while (part <= at.Count)
        {
            var from = part == 0 ? 0 : at[part - 1];
            var to = part < at.Count ? at[part] : axis.Length - 1;
            if (AxisSelfOverlap.Find(axis.AsSpan(from, to - from + 1), widthMm) is { } pair)
            {
                // The first of the two halves is looked at again.
                at.Insert(part, from + AxisSelfOverlap.Between(pair));
                bends.Insert(part, null);
                continue;
            }

            part++;
        }
    }

    // A road between two nodes of one fused junction lies under its platform, if it has one.
    private bool IsUnderOnePlatform(JunctionEdge edge) =>
        _junctionOf.TryGetValue(edge.From, out var start) && _junctionOf.TryGetValue(edge.To, out var end) && start == end
        && start.Pieces is not null;

    // [PREGUNTA: aplicada la recomendada] A footbridge is a strip with no platform of its own, so that the
    // partition has no hole; its deck and pillars are those of ADR-0018 (CA-H038-11).
    private RoadPieceKind KindOf(JunctionEdge edge)
    {
        var isDeck = edge.Section >= 0
            ? _planSections[edge.Section].IsDeck
            : _set.Roads.Section(new(edge.ExistingId)).TypeId == _set.Rules.Footbridge?.TypeId;

        return isDeck ? RoadPieceKind.Footbridge : RoadPieceKind.Strip;
    }

    // The vertices of the axis that are points of the stroke between two of its lines or arcs, and turn there.
    private List<int> BendsOf(JunctionEdge edge, Mm2[] axis)
    {
        var stroke = edge.Section >= 0 ? _planSections[edge.Section].Stroke : _set.Roads.Section(new(edge.ExistingId)).Stroke;

        // Only looked up, never walked.
        var points = stroke.Points[1..^1].ToArray().Select(point => point.Position).ToHashSet();

        return [.. Enumerable.Range(1, Math.Max(0, axis.Length - 2))
            .Where(vertex => points.Contains(axis[vertex]) && Turns(axis[vertex - 1], axis[vertex], axis[vertex + 1]))];
    }

    // A built road split off an arc keeps its chords as the points of its stroke (BuildRoadHandler): a point no
    // further off the line of its neighbours than the arc they would sample to two chords is a vertex of an arc,
    // as it is in the plan, and not a bend. A stroke whose way reverses there, onto the point before or along its
    // own line to another one, turns there: a vertex of an arc of two chords turns 90° at most (a half circle).
    internal static bool Turns(Mm2 before, Mm2 at, Mm2 after)
    {
        if (Reverses(before, at, after))
        {
            return true;
        }

        var (x, z) = ((double)after.X - before.X, (double)after.Z - before.Z);
        var chord = DetMath.Sqrt((x * x) + (z * z));
        var off = Math.Abs((x * ((double)at.Z - before.Z)) - (z * ((double)at.X - before.X))) / chord;
        if (2 * off > chord)
        {
            return true;
        }

        var sagitta = (int)Math.Max(0, Math.Floor(off) - RoundingOfThreePointsMm);

        return ArcSampling.ChordCount(before, after, sagitta) > ChordsOfAnArcVertex;
    }

    // In exact integers, so that it does not hang on the rounding of the runtime: the way in and the way out
    // point more than a right angle apart.
    private static bool Reverses(Mm2 before, Mm2 at, Mm2 after) =>
        (((long)at.X - before.X) * ((long)after.X - at.X)) + (((long)at.Z - before.Z) * ((long)after.Z - at.Z)) < 0;

    private JunctionPieces? BendAt(JunctionEdge edge, Mm2[] axis, int vertex)
    {
        JunctionBranch[] branches =
        [
            new(BehindABend, axis[vertex - 1], edge.WidthMm),
            new(AheadOfABend, axis[vertex + 1], edge.WidthMm),
        ];

        return JunctionBuilder.Build(edge.SegmentId, axis[vertex], branches, _set.Rules.JunctionShape);
    }

    private static BranchCut? BranchOf(JunctionPieces? bend, long segmentId)
    {
        foreach (var branch in bend is null ? [] : bend.Branches)
        {
            if (branch.Axis.SegmentId == segmentId)
            {
                return branch;
            }
        }

        return null;
    }

    public RoadPieces ToPieces()
    {
        var pieces = _pieces.OrderBy(piece => (piece.Kind, piece.Id, piece.Index)).ToImmutableArray();
        var edges = pieces.SelectMany(piece => piece.Contour.Select((from, i) =>
            new RoadPieceEdge(from, piece.Contour[(i + 1) % piece.Contour.Length]))).ToList();
        var present = edges.ToHashSet();

        return new([.. _vertices.ToArray()], pieces, [.. edges.Where(edge => !present.Contains(new(edge.To, edge.From)))]);
    }

    // Where the junction at the node starts the strip of the road, if the node has one that can be drawn; at a node
    // of a curve, the cut both its strips share (story 078).
    private StripEnd? CutAt(RoadStop node, long segmentId)
    {
        if (_set.CurveCutOf(node, segmentId) is { } curve)
        {
            return new(curve.Right, curve.Left, 0);
        }

        if (!_junctionOf.TryGetValue(node, out var junction) || junction.Pieces is not { } pieces)
        {
            return null;
        }

        var position = _set.PositionOf(node);
        foreach (var branch in pieces.Branches)
        {
            if (branch.Axis.SegmentId == segmentId && branch.Axis.Node == position)
            {
                return StripEnd.Of(branch);
            }
        }

        return null;
    }

    // Up the right edge from the start, across the end and back down the left edge. A free end is square.
    private static List<Mm2> StripRing(
        ReadOnlySpan<Mm2> axis, int widthMm, StripEnd? start, StripEnd? end, double marginMm)
    {
        var half = widthMm / 2.0;

        // The junction at the far end sees the road the other way round: its left is this right.
        var first = start ?? new StripEnd(Beside(axis, 0, -half), Beside(axis, 0, half), 0);
        var last = end ?? new StripEnd(Beside(axis, axis.Length - 1, half), Beside(axis, axis.Length - 1, -half), 0);
        var inner = VerticesBetweenCuts(axis, half, first, last, marginMm);
        var ring = new List<Mm2> { first.Right };
        foreach (var i in inner)
        {
            ring.Add(Beside(axis, i, -half));
        }

        ring.Add(last.Left);
        ring.Add(last.Right);
        for (var k = inner.Count - 1; k >= 0; k--)
        {
            ring.Add(Beside(axis, inner[k], half));
        }

        ring.Add(first.Left);

        return ring;
    }

    // The inner vertices of the axis past the cuts of its ends: a branch in an arc can be cut beyond its first chords,
    // which lie under the platform (story 070). Within the margin of a cut, nor one where the edge of the strip,
    // across the mean of its two chords, falls behind the cut (story 068).
    private static List<int> VerticesBetweenCuts(
        ReadOnlySpan<Mm2> axis, double half, StripEnd start, StripEnd end, double marginMm)
    {
        var lengths = new double[axis.Length];
        for (var i = 1; i < axis.Length; i++)
        {
            lengths[i] = lengths[i - 1] + DetMath.Sqrt(Predicates.Dot(axis[i - 1], axis[i], axis[i]));
        }

        var (first, last) = (start.CutMm, lengths[^1] - end.CutMm);
        var inner = new List<int>();
        for (var i = 1; i < axis.Length - 1; i++)
        {
            if (lengths[i] > first && lengths[i] < last
                && (lengths[i] - first >= marginMm || IsPast(start, axis, i, half))
                && (last - lengths[i] >= marginMm || IsPast(end, axis, i, half)))
            {
                inner.Add(i);
            }
        }

        return inner;
    }

    // Whether both edges of the strip at a vertex are on the side of a cut away from its node.
    private static bool IsPast(StripEnd cut, ReadOnlySpan<Mm2> axis, int vertex, double half) =>
        cut.IsPast(Beside(axis, vertex, -half)) && cut.IsPast(Beside(axis, vertex, half));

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

    // A bend of the stroke of a road, not drawn when its junction cannot be built, with its number along the road.
    private readonly record struct Bend(JunctionPieces? Drawn, int Ordinal);

    // Where a strip ends: its right and left corners seen from the node it ends at, and how far along it the cut is.
    private readonly record struct StripEnd(Mm2 Right, Mm2 Left, long CutMm)
    {
        public static StripEnd? Of(BranchCut? branch) => branch is { } cut
            ? new(cut.Axis.PointAt(cut.Cut, BranchSide.Right), cut.Axis.PointAt(cut.Cut, BranchSide.Left), cut.Cut)
            : null;

        // South is +Z, so the way out of the node is the line from the right corner to the left one turned (-z, x).
        // In exact integers.
        public bool IsPast(Mm2 point) =>
            (((long)point.X - Right.X) * ((long)Right.Z - Left.Z))
            + (((long)point.Z - Right.Z) * ((long)Left.X - Right.X)) > 0;
    }
}
