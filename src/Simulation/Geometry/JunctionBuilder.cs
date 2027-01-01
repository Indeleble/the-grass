using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.Geometry;

/// <summary>The junction of one node, as pieces in canonical form (ADR-0016 D4).</summary>
/// <remarks>
/// A platform with rounded corners and one strip per branch. Each branch is cut where its corners end; every
/// decision is taken on integers and only the positions of derived points use doubles (ADR-0016 D2).
/// </remarks>
public static class JunctionBuilder
{
    /// <summary>
    /// The pieces of the junction, or null when it cannot be drawn. The angle limits are not checked here, so
    /// that a junction over them can still be drawn.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// Fewer than two branches, a width that is not positive, two branches of one segment, a branch ending on
    /// the node, a stretch ending where it starts or a sagitta longer than half its chord.
    /// </exception>
    public static JunctionPieces? Build(
        long nodeId, Mm2 node, ReadOnlySpan<JunctionBranch> branches, JunctionShape shape) =>
        BuildOrReason(nodeId, node, branches, shape).Pieces;

    /// <summary>
    /// The same, also saying why there are no pieces: <see cref="JunctionLimits.AngleReason"/> when two
    /// branches leave the same way, and <see cref="JunctionLimits.OverlapReason"/> when a corner reaches the
    /// end of a branch or the pieces would cover each other.
    /// </summary>
    public static (JunctionPieces? Pieces, string? Reason) BuildOrReason(
        long nodeId, Mm2 node, ReadOnlySpan<JunctionBranch> branches, JunctionShape shape) =>
        FromRing(nodeId, AnticlockwiseFromLowest(node, AxesOf(node, branches)), shape, innerHalfWidthMm: 0);

    /// <summary>
    /// The pieces round branches given anticlockwise, each from its own node: one platform and a strip each.
    /// </summary>
    internal static (JunctionPieces? Pieces, string? Reason) FromRing(
        long platformId, BranchAxis[] ring, JunctionShape shape, int innerHalfWidthMm)
    {
        var (draft, reason) = Prepare(platformId, ring, shape, innerHalfWidthMm);
        if (draft is null)
        {
            return (null, reason);
        }

        var pieces = ShareBorders(draft) ? Assemble(draft) : null;

        return (pieces, pieces is null ? JunctionLimits.OverlapReason : null);
    }

    /// <summary>
    /// The first half of <see cref="FromRing"/>: the corners and where each strip starts. A network needs the
    /// cuts of every junction before the roads that join two of them can be drawn.
    /// </summary>
    internal static (JunctionDraft? Draft, string? Reason) Prepare(
        long platformId, BranchAxis[] ring, JunctionShape shape, int innerHalfWidthMm)
    {
        // Only the outline of everything together covers the road between fused nodes whatever the angles of the others.
        if (Array.Exists(ring, axis => axis.Node != ring[0].Node))
        {
            return LooseEnds.Prepare(platformId, ring, shape, innerHalfWidthMm);
        }

        var prepared = PrepareWithAStripEach(platformId, ring, shape);

        return prepared.Reason == JunctionLimits.OverlapReason && Array.Exists(ring, axis => axis.EndsLoose)
            ? LooseEnds.Prepare(platformId, ring, shape, innerHalfWidthMm)
            : prepared;
    }

    // Round a single node, where no road runs on top of another.
    private static (JunctionDraft? Draft, string? Reason) PrepareWithAStripEach(
        long platformId, BranchAxis[] ring, JunctionShape shape)
    {
        var onTop = new bool[ring.Length];
        if (JunctionCorners.Of(ring, onTop, shape, innerHalfWidthMm: 0) is not { } corners)
        {
            return (null, JunctionLimits.AngleReason);
        }

        return JunctionCorners.CutsOf(ring, corners) is { } cuts
            ? (new(platformId, ring, onTop, corners, cuts, shape.ToleranceMm), null)
            : (null, JunctionLimits.OverlapReason);
    }

    /// <summary>
    /// Roads on top of each other start level and have one border, with no corner between them. False when
    /// that cannot be done. Every junction joined by a road does this before any of them is assembled.
    /// </summary>
    internal static bool ShareBorders(JunctionDraft draft)
    {
        var (ring, onTop, cuts) = (draft.Ring, draft.OnTop, draft.Cuts);
        if (!SideBySideRoads.Join(ring, onTop, cuts, draft.ToleranceMm))
        {
            return false;
        }

        for (var i = 0; i < ring.Length; i++)
        {
            if (onTop[i])
            {
                draft.Corners[i] = new(cuts[i], cuts[(i + 1) % ring.Length], 0);
            }
        }

        return true;
    }

    /// <summary>How far from the node its platform reaches, however short its branches are.</summary>
    internal static long CoreRadius(Mm2 node, ReadOnlySpan<JunctionBranch> branches, JunctionShape shape)
    {
        var axes = AnticlockwiseFromLowest(node, AxesOf(node, branches));

        return JunctionCorners.RadiusOf(axes, shape);
    }

    // Sorted by segment identifier.
    internal static BranchAxis[] AxesOf(Mm2 node, ReadOnlySpan<JunctionBranch> branches)
    {
        if (branches.Length < 2)
        {
            throw new ArgumentException("A node joins at least two branches.", nameof(branches));
        }

        var sorted = branches.ToArray();
        Array.Sort(sorted, static (first, second) => first.SegmentId.CompareTo(second.SegmentId));
        var axes = new BranchAxis[sorted.Length];
        for (var i = 0; i < sorted.Length; i++)
        {
            if (sorted[i].WidthMm <= 0)
            {
                throw new ArgumentException("A branch has a positive width.", nameof(branches));
            }

            if (i > 0 && sorted[i].SegmentId == sorted[i - 1].SegmentId)
            {
                throw new ArgumentException("A segment leaves a node only once.", nameof(branches));
            }

            axes[i] = new BranchAxis(node, sorted[i]);
        }

        return axes;
    }

    internal static BranchAxis[] AnticlockwiseFromLowest(Mm2 node, BranchAxis[] axes)
    {
        var lowest = axes[0];
        Array.Sort(axes, (first, second) =>
        {
            var byAngle = Predicates.CompareAngularOrder(node, first.Heading, second.Heading);

            return byAngle != 0 ? byAngle : first.SegmentId.CompareTo(second.SegmentId);
        });
        var start = Array.IndexOf(axes, lowest);

        return [.. axes[start..], .. axes[..start]];
    }

    internal static JunctionPieces? Assemble(JunctionDraft draft)
    {
        var (platformId, axes, corners, cuts) = (draft.PlatformId, draft.Ring, draft.Corners, draft.Cuts);
        var vertices = new SharedVertexList();
        var pieces = new List<JunctionPiece>(axes.Length + 1);
        var platform = draft.Covered is null ? PlatformRing(axes, corners, cuts) : LooseEnds.PlatformOf(draft);
        if (HasArea(platform))
        {
            pieces.Add(new(platformId, JunctionPieceKind.Platform, vertices.Contour(platform)));
        }

        for (var i = 0; i < axes.Length; i++)
        {
            var strip = vertices.Contour(StripRing(axes[i], cuts[i]));
            pieces.Add(new(axes[i].SegmentId, JunctionPieceKind.Strip, strip));
        }

        pieces.Sort(static (first, second) => (first.Id, first.Kind).CompareTo((second.Id, second.Kind)));
        var contours = pieces.ConvertAll(static piece => piece.Contour.ToArray());
        var positions = vertices.ToArray();

        return JunctionOverlap.IsPartition(positions, contours)
            ? new(positions, [.. pieces], vertices.Border(contours), BranchesOf(draft))
            : null;
    }

    // Those with a strip, in the order of the ring, and then those the platform takes whole.
    private static BranchCut[] BranchesOf(JunctionDraft draft) =>
    [
        .. draft.Ring.Select((axis, i) => new BranchCut(axis, draft.Cuts[i])),
        .. draft.TakenWhole.Select(taken => new BranchCut(taken, taken.Length)),
    ];

    // Anticlockwise round the node: up the right edge of each branch, across its cut, back down its left edge
    // and round the corner to the next one.
    private static List<Mm2> PlatformRing(BranchAxis[] axes, Corner[] corners, long[] cuts)
    {
        var ring = new List<Mm2>();
        for (var i = 0; i < axes.Length; i++)
        {
            var previous = corners[(i + axes.Length - 1) % axes.Length];
            var next = axes[(i + 1) % axes.Length];
            var reach = (long)corners[i].Reach;
            axes[i].AddEdge(ring, (long)previous.NextReach, cuts[i], BranchSide.Right);
            axes[i].AddEdge(ring, cuts[i], reach, BranchSide.Left);
            ring.AddRange(JunctionCorners.RoundingOf(corners[i], axes[i], next));
        }

        return ring;
    }

    private static List<Mm2> StripRing(BranchAxis axis, long cut)
    {
        var ring = new List<Mm2>();
        axis.AddSide(ring, cut, BranchSide.Right);
        var left = new List<Mm2>();
        axis.AddSide(left, cut, BranchSide.Left);
        left.Reverse();
        ring.AddRange(left);

        return ring;
    }

    private static bool HasArea(List<Mm2> ring)
    {
        Int128 twice = 0;
        for (var i = 1; i < ring.Count - 1; i++)
        {
            twice += Predicates.Cross(ring[0], ring[i], ring[i + 1]);
        }

        return twice != 0;
    }
}

/// <summary>A junction whose strips are cut but not yet drawn.</summary>
internal sealed record JunctionDraft(
    long PlatformId, BranchAxis[] Ring, bool[] OnTop, Corner[] Corners, long[] Cuts, int ToleranceMm)
{
    /// <summary>The roads that end loose inside the platform: they are branches with no strip.</summary>
    public BranchAxis[] TakenWhole { get; init; } = [];

    /// <summary>
    /// The closed paths the platform covers besides the start of each strip. Every fused junction has them, with loose
    /// roads or without; null for a single node whose corners all fit on its roads.
    /// </summary>
    public IReadOnlyList<Mm2[]>? Covered { get; init; }
}
