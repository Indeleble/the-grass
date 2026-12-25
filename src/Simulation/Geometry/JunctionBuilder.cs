using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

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
        Build(nodeId, node, branches, shape, out _);

    /// <summary>
    /// The same, also saying why there are no pieces: <see cref="JunctionLimits.AngleReason"/> when two
    /// branches leave the same way, and <see cref="JunctionLimits.OverlapReason"/> when a corner reaches the
    /// end of a branch or the pieces would cover each other.
    /// </summary>
    public static JunctionPieces? Build(
        long nodeId, Mm2 node, ReadOnlySpan<JunctionBranch> branches, JunctionShape shape, out string? reason)
    {
        var axes = AnticlockwiseFromLowest(node, AxesOf(node, branches));

        return FromRing(nodeId, axes, shape, innerHalfWidthMm: 0, out reason);
    }

    /// <summary>
    /// The pieces round branches given anticlockwise, each from its own node: one platform and a strip each.
    /// </summary>
    internal static JunctionPieces? FromRing(
        long platformId, BranchAxis[] ring, JunctionShape shape, int innerHalfWidthMm, out string? reason)
    {
        var draft = Prepare(platformId, ring, shape, innerHalfWidthMm, out reason);
        if (draft is null)
        {
            return null;
        }

        var pieces = ShareBorders(draft) ? Assemble(draft) : null;
        reason = pieces is null ? JunctionLimits.OverlapReason : null;

        return pieces;
    }

    /// <summary>
    /// The first half of <see cref="FromRing"/>: the corners and where each strip starts. A network needs the
    /// cuts of every junction before the roads that join two of them can be drawn.
    /// </summary>
    internal static JunctionDraft? Prepare(
        long platformId, BranchAxis[] ring, JunctionShape shape, int innerHalfWidthMm, out string? reason)
    {
        var onTop = new bool[ring.Length];
        for (var i = 0; i < ring.Length; i++)
        {
            onTop[i] = SideBySideRoads.AreOnTop(ring[i], ring[(i + 1) % ring.Length], shape.ToleranceMm);
        }

        if (CornersOf(ring, onTop, shape, innerHalfWidthMm) is not { } corners)
        {
            reason = JunctionLimits.AngleReason;

            return null;
        }

        var cuts = Cuts(ring, corners);
        reason = cuts is null ? JunctionLimits.OverlapReason : null;
        if (cuts is null)
        {
            return null;
        }

        SideBySideRoads.LevelCuts(ring, onTop, cuts);

        return new(platformId, ring, onTop, corners, cuts, shape.ToleranceMm);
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

    // The corner after each branch; null when two of them leave one node the same way. Roads on top of each
    // other only have to clear the road between their nodes.
    private static Corner[]? CornersOf(
        BranchAxis[] ring, bool[] onTop, JunctionShape shape, int innerHalfWidthMm)
    {
        var corners = new Corner[ring.Length];
        for (var i = 0; i < ring.Length; i++)
        {
            var next = ring[(i + 1) % ring.Length];
            var found = onTop[i]
                ? new Corner(innerHalfWidthMm, innerHalfWidthMm, 0)
                : Between(ring[i], next, shape, innerHalfWidthMm);
            if (found is not { } corner)
            {
                return null;
            }

            corners[i] = corner;
            if (ring[i].Node == next.Node && corner.Reach == 0 && corner.NextReach == 0)
            {
                next.ShareRightEdgeStart(ring[i], shape.ToleranceMm);
            }
        }

        return corners;
    }

    /// <summary>How far from the node its platform reaches, however short its branches are.</summary>
    internal static long CoreRadius(Mm2 node, ReadOnlySpan<JunctionBranch> branches, JunctionShape shape)
    {
        var axes = AnticlockwiseFromLowest(node, AxesOf(node, branches));
        long radius = 0;
        for (var i = 0; i < axes.Length; i++)
        {
            var next = (i + 1) % axes.Length;
            if (Between(axes[i], axes[next], shape, innerHalfWidthMm: 0) is { } corner)
            {
                radius = Math.Max(radius, CornerPointRadius(corner.Reach, axes[i].WidthMm));
                radius = Math.Max(radius, CornerPointRadius(corner.NextReach, axes[next].WidthMm));
            }
        }

        return radius;
    }

    // The distance to the point of an edge level with the end of a corner.
    private static long CornerPointRadius(Int128 reach, int widthMm)
    {
        var along = Int128.Max(reach, 0);

        return (long)Exact.Root((UInt128)((along * along) + ((Int128)widthMm * widthMm / 4)));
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

    // The corner from the left edge of a branch to the right edge of the next one anticlockwise. The two may
    // leave different nodes of a fused junction, joined by a road of the given half width. Null when they
    // leave one node the same way.
    private static Corner? Between(BranchAxis axis, BranchAxis next, JunctionShape shape, int innerHalfWidthMm)
    {
        // The way of the next branch, seen from the node of this one.
        var nextWay = new Mm2(
            next.Heading.X - next.Node.X + axis.Node.X, next.Heading.Z - next.Node.Z + axis.Node.Z);
        var turn = Predicates.Orientation(axis.Node, axis.Heading, nextWay);
        var dot = Predicates.Dot(axis.Node, axis.Heading, nextWay);
        var oneNode = axis.Node == next.Node;
        if (turn == 0 && dot > 0)
        {
            // Side by side out of two nodes: straight across, level with the edge of the road between them.
            return oneNode ? null : new Corner(innerHalfWidthMm, innerHalfWidthMm, 0);
        }

        // In line, or so nearly that the edges only meet far behind the node: one width tapers into the other.
        var taper = Math.Abs(axis.WidthMm - next.WidthMm) / 2;
        var straight = new Corner(taper, taper, 0);
        var opening = new Opening(
            (Int128)axis.HeadingLength * next.HeadingLength,
            dot,
            Int128.Abs(Predicates.Cross(axis.Node, axis.Heading, nextWay)));
        if (IsInLine(opening, Math.Max(axis.WidthMm, next.WidthMm), shape))
        {
            return straight;
        }

        if (turn < 0)
        {
            return oneNode ? AroundTheNode(opening, axis.WidthMm, next.WidthMm) : new Corner(0, 0, 0);
        }

        // How far along each edge both meet: (other half width + own half width * cos) / sin.
        var (shift, nextShift) = Shifts(axis, next.Node, nextWay, next.HeadingLength);
        var reach = MeetingDistance(opening, axis.WidthMm, next.WidthMm) + shift;
        var nextReach = MeetingDistance(opening, next.WidthMm, axis.WidthMm) + nextShift;
        var farthestBehind = shape.MaxTangentMm + BranchAxis.LengthBetween(axis.Node, next.Node);

        return Int128.Min(reach, nextReach) < -farthestBehind
            ? straight
            : WithFillet(new(reach, nextReach, 0), opening, shape);
    }

    // How much farther along each edge they meet because the next one leaves another node: with D from one
    // node to the other, cross(D, next) / cross(own, next) ways of this one and cross(D, own) / the same of
    // the next. Nothing for one node.
    private static (Int128 Own, Int128 Next) Shifts(
        BranchAxis axis, Mm2 nextNode, Mm2 nextWay, long nextLength)
    {
        Int128 across = Predicates.Cross(axis.Node, axis.Heading, nextWay);
        var sign = Int128.Sign(across);

        return (
            Exact.Rounded(
                sign * (Int128)Predicates.Cross(axis.Node, nextNode, nextWay) * axis.HeadingLength,
                sign * across),
            Exact.Rounded(
                sign * (Int128)Predicates.Cross(axis.Node, nextNode, axis.Heading) * nextLength,
                sign * across));
    }

    // Opposite ways, so nearly that two roads of that width would have a corner within the tolerance. Both
    // sides of the pair get the same answer: (half width + radius) * sin / 2 <= tolerance.
    private static bool IsInLine(Opening opening, int widthMm, JunctionShape shape) =>
        opening.Dot < 0
        && (widthMm + (2L * shape.CornerRadiusMm)) * opening.Across <= 4 * shape.ToleranceMm * opening.Lengths;

    // Over half a turn: the platform goes round the node, bulging away from it.
    private static Corner AroundTheNode(Opening opening, int widthMm, int nextWidthMm)
    {
        var meanHalfWidth = ((double)widthMm + nextWidthMm) / 4;

        return new(0, 0, GeoRound.ToInt32(-meanHalfWidth * (1 - opening.HalfAngleSine)));
    }

    private static Int128 MeetingDistance(Opening opening, int ownWidthMm, int otherWidthMm) => Exact.Rounded(
        (ownWidthMm * opening.OnePlusCosine) + ((otherWidthMm - ownWidthMm) * opening.Lengths),
        2 * opening.Across);

    // Moves both reaches out to where an arc of the corner radius touches the edges, within the maximum.
    private static Corner WithFillet(Corner sharp, Opening opening, JunctionShape shape)
    {
        var tangent = Int128.Clamp(
            Exact.Rounded(shape.CornerRadiusMm * opening.OnePlusCosine, opening.Across), 0, shape.MaxTangentMm);
        if (tangent == 0)
        {
            return sharp;
        }

        var radius = (double)tangent * (double)opening.Across / (double)opening.OnePlusCosine;
        var sagitta = GeoRound.ToInt32(radius * (1 - opening.HalfAngleSine));

        return new(sharp.Reach + tangent, sharp.NextReach + tangent, sagitta);
    }

    // Where each strip starts: past the corners of both its edges. Null when that leaves no strip.
    private static long[]? Cuts(BranchAxis[] axes, Corner[] corners)
    {
        var cuts = new long[axes.Length];
        for (var i = 0; i < axes.Length; i++)
        {
            var previous = corners[(i + axes.Length - 1) % axes.Length];
            var cut = Int128.Max(0, Int128.Max(previous.NextReach, corners[i].Reach));
            if (cut >= axes[i].Length)
            {
                return null;
            }

            cuts[i] = (long)cut;
        }

        return cuts;
    }

    internal static JunctionPieces? Assemble(JunctionDraft draft)
    {
        var (platformId, axes, corners, cuts) = (draft.PlatformId, draft.Ring, draft.Corners, draft.Cuts);
        var vertices = new SharedVertexList();
        var pieces = new List<JunctionPiece>(axes.Length + 1);
        var platform = PlatformRing(axes, corners, cuts);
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

        var branches = new BranchCut[axes.Length];
        for (var i = 0; i < axes.Length; i++)
        {
            branches[i] = new(axes[i], cuts[i]);
        }

        return JunctionOverlap.IsPartition(positions, contours)
            ? new(positions, [.. pieces], vertices.Border(contours), branches)
            : null;
    }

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
            AddArc(
                ring,
                axes[i].PointAt(reach, BranchSide.Left),
                next.PointAt((long)corners[i].NextReach, BranchSide.Right),
                corners[i].SagittaMm);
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

    private static void AddArc(List<Mm2> ring, Mm2 start, Mm2 end, int sagittaMm)
    {
        // Rounding the ends to the grid may leave the chord a hair short for the sagitta.
        var halfChord = (int)(BranchAxis.LengthBetween(start, end) / 2);
        var sagitta = Math.Clamp(sagittaMm, -halfChord, halfChord);
        var arc = new Mm2[ArcSampling.ChordCount(start, end, sagitta) + 1];
        ArcSampling.WriteVertices(start, end, sagitta, arc);
        ring.AddRange(arc);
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

    // The angle between two ways, as the product of their lengths and their dot and cross products with it.
    private readonly record struct Opening(Int128 Lengths, long Dot, Int128 Across)
    {
        // Near half a turn the lengths, rounded down, are too coarse to add to the dot product: the same
        // value then comes from (L + D) (L - D) = across^2.
        public Int128 OnePlusCosine =>
            Dot >= 0 ? Lengths + Dot : Exact.Rounded(Across * Across, Lengths - Dot);

        public double HalfAngleSine =>
            DetMath.Sqrt((double)Int128.Max(Lengths - Dot, 0) / (double)(2 * Lengths));
    }

}

/// <summary>How far from the node the corner ends on each of its two edges, and the bulge of its arc.</summary>
internal readonly record struct Corner(Int128 Reach, Int128 NextReach, int SagittaMm);

/// <summary>A junction whose strips are cut but not yet drawn.</summary>
internal sealed record JunctionDraft(
    long PlatformId, BranchAxis[] Ring, bool[] OnTop, Corner[] Corners, long[] Cuts, int ToleranceMm);

/// <summary>The sign of the offset to the left of the way out of a node.</summary>
internal enum BranchSide
{
    Right = -1,
    Left = 1,
}

/// <summary>
/// A branch seen from its node: the way it leaves and its sampled axis, continuation included, with whole lengths.
/// </summary>
internal sealed class BranchAxis
{
    private readonly Mm2[] _axis;

    // For each chord of the axis, whether it is a whole line and not a part of an arc.
    private readonly bool[] _isLine;
    private readonly long[] _lengths;
    private Mm2? _sharedRightStart;
    private Border? _rightBorder;
    private Border? _leftBorder;
    private (BranchAxis Road, long Cut, int ShortMm)? _farEnd;

    public BranchAxis(Mm2 node, JunctionBranch branch)
    {
        Node = node;
        IsStraight = branch.SagittaMm == 0;
        SegmentId = branch.SegmentId;
        WidthMm = branch.WidthMm;
        Heading = HeadingOf(node, branch);
        HeadingLength = LengthBetween(node, Heading);

        (_axis, _isLine) = AxisThrough(node, branch);
        _lengths = new long[_axis.Length];
        for (var i = 1; i < _axis.Length; i++)
        {
            _lengths[i] = _lengths[i - 1] + LengthBetween(_axis[i - 1], _axis[i]);
        }
    }

    public Mm2 Node { get; }

    /// <summary>Whether it leaves the node along a line; it may bend further on, in its continuation.</summary>
    public bool IsStraight { get; }

    public long SegmentId { get; }

    public int WidthMm { get; }

    /// <summary>A point on the tangent at the node, about a chord away: the end itself for a line.</summary>
    public Mm2 Heading { get; }

    public long HeadingLength { get; }

    public long Length => _lengths[^1];

    /// <summary>
    /// How far this junction may shape the road: just short of where the one at its other end cuts it, so that
    /// a step there stays off that cut.
    /// </summary>
    public long Limit => _farEnd is { } far ? Length - far.Cut - far.ShortMm : Length;

    /// <summary>
    /// Tells the road that it ends on another junction, which sees it as <paramref name="far"/>. Ignored when
    /// the two cuts leave no road between them.
    /// </summary>
    public void JoinFarEnd(BranchAxis far, long farCut, long cut, int shortMm)
    {
        if (Length - farCut - shortMm > cut)
        {
            _farEnd = (far, farCut, shortMm);
        }
    }

    /// <summary>Whether the junction at the other end takes the road over at that distance.</summary>
    public bool ReachesFarCut(long distance, int toleranceMm) =>
        _farEnd is not null && Limit <= distance + toleranceMm;

    /// <summary>
    /// How far along the axis from the node the point of it closest to this one is: the whole lengths of the
    /// chords before it, as the cut and the ramp measure, plus the way along its own chord.
    /// </summary>
    public long DistanceAlong(Mm2 point)
    {
        long along = 0;
        long nearest = long.MaxValue;
        for (var k = 0; k < _axis.Length - 1; k++)
        {
            var chord = AxisQueries.ClosestPointOnAxis(
                point, [new(SegmentId, _axis.AsMemory(k, 2))], int.MaxValue)!.Value;
            if (chord.SquaredDistanceMm2 < nearest)
            {
                nearest = chord.SquaredDistanceMm2;
                along = Math.Min(_lengths[k] + chord.LengthAlongMm, _lengths[k + 1]);
            }
        }

        // A vertex of the far end is rounded to the grid, so it may read a millimetre short of the end.
        return along >= Length - 1 ? Length : along;
    }

    /// <summary>
    /// Whether both are straight roads that leave different nodes the same way: where their strips share
    /// vertices they are one carriageway.
    /// </summary>
    public bool RunsBeside(BranchAxis other) =>
        Node != other.Node
        && IsStraight
        && other.IsStraight
        && (((Int128)((long)Heading.X - Node.X) * ((long)other.Heading.X - other.Node.X))
            + ((Int128)((long)Heading.Z - Node.Z) * ((long)other.Heading.Z - other.Node.Z))) > 0;

    /// <summary>The distance in whole millimetres, rounded down.</summary>
    public static long LengthBetween(Mm2 from, Mm2 to) =>
        (long)Exact.Root((UInt128)Predicates.Dot(from, to, to));

    /// <summary>The heading moved sideways by the tolerance on each axis: to the left with +1.</summary>
    public Mm2 Opened(int toLeft, int toleranceMm) => new(
        Heading.X + (toleranceMm * Math.Sign(toLeft * ((long)Heading.Z - Node.Z))),
        Heading.Z - (toleranceMm * Math.Sign(toLeft * ((long)Heading.X - Node.X))));

    /// <summary>The edge from one distance to the other, either way, through the vertices in between.</summary>
    public void AddEdge(List<Mm2> ring, long from, long to, BranchSide side)
    {
        ring.Add(PointAt(from, side));
        var step = from < to ? 1 : -1;
        for (var i = step > 0 ? 1 : _axis.Length - 2; i > 0 && i < _axis.Length - 1; i += step)
        {
            if (_lengths[i] > Math.Min(from, to) && _lengths[i] < Math.Max(from, to))
            {
                ring.Add(PointAt(_lengths[i], side));
            }
        }

        ring.Add(PointAt(to, side));
    }

    // Where the edge of the previous road meets this one at the node, both name one position: computed twice,
    // rounding could leave two points that should be the same a millimetre apart.
    public void ShareRightEdgeStart(BranchAxis previous, int toleranceMm)
    {
        var theirs = previous.PointAt(0, BranchSide.Left);
        var ours = PointAt(0, BranchSide.Right);
        if (Math.Abs(theirs.X - ours.X) <= toleranceMm && Math.Abs(theirs.Z - ours.Z) <= toleranceMm)
        {
            _sharedRightStart = theirs;
        }
    }

    /// <summary>
    /// Gives one side of the strip a border shared with a road on top of this one: these points, from the cut
    /// outwards, instead of the edge. A road that continues goes on from them to its end.
    /// </summary>
    public void ShareBorder(BranchSide side, long cut, Mm2[] points, bool continues)
    {
        if (side == BranchSide.Right)
        {
            _rightBorder = new(cut, points, continues, null);
        }
        else
        {
            _leftBorder = new(cut, points, continues, null);
        }
    }

    /// <summary>
    /// Makes this road, which outlasts the other one, keep that border as far as the other road goes: past
    /// the other junction's cut its own edge would leave the step at a grazing angle.
    /// </summary>
    public void Follow(BranchSide side, BranchAxis road)
    {
        if (side == BranchSide.Right)
        {
            _rightBorder = _rightBorder!.Value with { Follows = road };
        }
        else
        {
            _leftBorder = _leftBorder!.Value with { Follows = road };
        }
    }

    /// <summary>One side of the strip, from the cut outwards.</summary>
    public void AddSide(List<Mm2> ring, long cut, BranchSide side)
    {
        if (_farEnd is { } far && (HasBorder || far.Road.HasBorder))
        {
            AddSharedStretch(ring, cut, side);
        }
        else if (BorderOn(side) is { } border)
        {
            ring.AddRange(border.Points);
            if (border.Continues)
            {
                ring.Add(PointAt(Length, side));
            }

            border.Follows?.AddBeyond(ring, Opposite(side), continues: true);
        }
        else
        {
            AddEdge(ring, cut, Length, side);
        }
    }

    private bool HasBorder => _rightBorder is not null || _leftBorder is not null;

    // Between the two cuts both junctions list the same points: what each one puts there, from its own end.
    private void AddSharedStretch(List<Mm2> ring, long cut, BranchSide side)
    {
        ring.AddRange(OwnPoints(cut, side));
        AddBeyond(ring, side, BorderOn(side)?.Continues ?? true);
    }

    // What the other junction has on that side, backwards, and the far end of a road that goes on.
    private void AddBeyond(List<Mm2> ring, BranchSide side, bool continues)
    {
        if (_farEnd is not { } far)
        {
            return;
        }

        var theirs = far.Road.OwnPoints(far.Cut, Opposite(side));
        for (var i = theirs.Length - 1; i >= 0; i--)
        {
            ring.Add(theirs[i]);
        }

        if (continues && far.Cut > 0)
        {
            ring.Add(PointAt(Length, side));
        }
    }

    private Mm2[] OwnPoints(long cut, BranchSide side) => BorderOn(side)?.Points ?? [PointAt(cut, side)];

    private static BranchSide Opposite(BranchSide side) =>
        side == BranchSide.Right ? BranchSide.Left : BranchSide.Right;

    /// <summary>A point of a straight branch: how far from the node and how far to its left.</summary>
    public Mm2 Beside(long distance, double toLeftMm) => Offset((Node.X, Node.Z), WayAt(0), distance, toLeftMm);

    /// <summary>Half a width to one side of the axis. Up to the node, along the tangent, also behind it.</summary>
    public Mm2 PointAt(long distance, BranchSide side)
    {
        if (BorderOn(side) is { } border && distance == border.Cut)
        {
            return border.Points[0];
        }

        return EdgeAt(distance, side);
    }

    // The same, whatever border the side has been given.
    private Mm2 EdgeAt(long distance, BranchSide side)
    {
        if (distance == 0 && side == BranchSide.Right && _sharedRightStart is { } shared)
        {
            return shared;
        }

        var toLeft = (int)side * (WidthMm / 2.0);
        if (distance <= 0)
        {
            return Beside(distance, toLeft);
        }

        if (distance >= Length)
        {
            return Offset((_axis[^1].X, _axis[^1].Z), WayAt(_axis.Length - 1), 0, toLeft);
        }

        var found = Array.BinarySearch(_lengths, distance);
        var from = found >= 0 ? found : ~found - 1;
        var fraction = (double)(distance - _lengths[from]) / (_lengths[from + 1] - _lengths[from]);
        var (a, b) = (_axis[from], _axis[from + 1]);
        var (before, after) = (WayAt(from), WayAt(from + 1));

        // The way turns evenly along the chord, so that the edge on the inside of a curve never folds back.
        var way = Normalised(
            before.X + ((after.X - before.X) * fraction), before.Z + ((after.Z - before.Z) * fraction));

        return Offset(
            (a.X + (((double)b.X - a.X) * fraction), a.Z + (((double)b.Z - a.Z) * fraction)), way, 0, toLeft);
    }

    private Border? BorderOn(BranchSide side) => side == BranchSide.Right ? _rightBorder : _leftBorder;

    // The way of the road at a vertex of its axis: the tangent at the node, the last chord at the end, the line
    // where a line meets an arc, so that its edges stay parallel to it, and the mean of the two chords at any other.
    private (double X, double Z) WayAt(int vertex)
    {
        if (vertex == 0)
        {
            return Unit(Node, Heading);
        }

        var before = Unit(_axis[vertex - 1], _axis[vertex]);
        if (vertex == _axis.Length - 1)
        {
            return before;
        }

        var after = Unit(_axis[vertex], _axis[vertex + 1]);
        if (_isLine[vertex - 1] != _isLine[vertex])
        {
            return _isLine[vertex] ? after : before;
        }

        return Normalised(before.X + after.X, before.Z + after.Z);
    }

    // The vertices of the first line or arc and of those it goes on through, each joint written once.
    private static (Mm2[] Axis, bool[] IsLine) AxisThrough(Mm2 node, JunctionBranch branch)
    {
        JunctionStretch[] stretches = [new(branch.End, branch.SagittaMm), .. branch.Continuation.Span];
        var axis = new List<Mm2> { node };
        var isLine = new List<bool>();
        foreach (var stretch in stretches)
        {
            Predicates.RequireDirection(axis[^1], stretch.End, nameof(branch));
            foreach (var vertex in Sampled(axis[^1], stretch).AsSpan(1))
            {
                axis.Add(vertex);
                isLine.Add(stretch.SagittaMm == 0);
            }
        }

        return ([.. axis], [.. isLine]);
    }

    private static Mm2[] Sampled(Mm2 start, JunctionStretch stretch)
    {
        var vertices = new Mm2[ArcSampling.ChordCount(start, stretch.End, stretch.SagittaMm) + 1];
        ArcSampling.WriteVertices(start, stretch.End, stretch.SagittaMm, vertices);

        return vertices;
    }

    private static Mm2 HeadingOf(Mm2 node, JunctionBranch branch)
    {
        if (branch.SagittaMm == 0)
        {
            Predicates.RequireDirection(node, branch.End, nameof(branch));

            return branch.End;
        }

        // The way the arc arrives at the node when walked from its end, turned round.
        var arrival = Tangent.AtEndOf(branch.End, node, -branch.SagittaMm);
        var chord = LengthBetween(node, branch.End);
        var length = arrival.Length();

        return new(
            Exact.ToGrid(node.X - Exact.Rounded(arrival.Ahead(new(1, 0)) * chord, length)),
            Exact.ToGrid(node.Z - Exact.Rounded(arrival.Ahead(new(0, 1)) * chord, length)));
    }

    private static (double X, double Z) Unit(Mm2 from, Mm2 to) =>
        Normalised((double)to.X - from.X, (double)to.Z - from.Z);

    private readonly record struct Border(long Cut, Mm2[] Points, bool Continues, BranchAxis? Follows);

    private static (double X, double Z) Normalised(double x, double z)
    {
        var length = DetMath.Sqrt((x * x) + (z * z));

        return (x / length, z / length);
    }

    private static Mm2 Offset((double X, double Z) from, (double X, double Z) way, long along, double toLeft)
    {
        // South is +Z, so the left of a way (x, z) is (z, -x).
        return new(
            GeoRound.ToInt32(from.X + (way.X * along) + (way.Z * toLeft)),
            GeoRound.ToInt32(from.Z + (way.Z * along) - (way.X * toLeft)));
    }
}
