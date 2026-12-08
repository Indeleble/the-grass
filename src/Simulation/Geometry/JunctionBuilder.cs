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
    /// <summary>Reason code of a pair of branches closer than the minimum angle.</summary>
    public const string AngleReason = "junction_angle";

    /// <summary>
    /// The pieces of the junction, or null when the platform does not fit on its branches: two of them leave
    /// the same way or a corner reaches the end of one. The angle limits are not checked here, so that a
    /// junction over them can still be drawn.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// Fewer than two branches, a width that is not positive, two branches of one segment, a branch ending on
    /// the node or a sagitta longer than half its chord.
    /// </exception>
    public static JunctionPieces? Build(
        long nodeId, Mm2 node, ReadOnlySpan<JunctionBranch> branches, JunctionShape shape)
    {
        var axes = AnticlockwiseFromLowest(node, AxesOf(node, branches));
        var corners = new Corner[axes.Length];
        for (var i = 0; i < axes.Length; i++)
        {
            var next = axes[(i + 1) % axes.Length];
            if (Between(axes[i], next, shape) is not { } corner)
            {
                return null;
            }

            corners[i] = corner;
            if (corner.Reach == 0 && corner.NextReach == 0)
            {
                next.ShareRightEdgeStart(axes[i], shape.ToleranceMm);
            }
        }

        return Cuts(axes, corners) is { } cuts ? Assemble(nodeId, axes, corners, cuts) : null;
    }

    /// <summary>The same, also saying why there are no pieces.</summary>
    public static JunctionPieces? Build(
        long nodeId, Mm2 node, ReadOnlySpan<JunctionBranch> branches, JunctionShape shape, out string? reason)
    {
        // Signature only: no reason yet.
        reason = null;

        return Build(nodeId, node, branches, shape);
    }

    /// <summary>
    /// The first pair of segments, by identifier, whose branches are closer than their minimum angle, or null.
    /// A pair that opening each end by the tolerance would bring up to the minimum is allowed, because no end
    /// on the grid is exactly at 30 or 20 degrees.
    /// </summary>
    /// <exception cref="ArgumentException">The branches that <see cref="Build"/> rejects.</exception>
    public static (long First, long Second)? FindNarrowAngle(
        Mm2 node, ReadOnlySpan<JunctionBranch> branches, JunctionAngleLimits limits)
    {
        var axes = AxesOf(node, branches);
        for (var i = 0; i < axes.Length; i++)
        {
            for (var j = i + 1; j < axes.Length; j++)
            {
                var narrowRoads = Math.Max(axes[i].WidthMm, axes[j].WidthMm) <= limits.NarrowRoadMaxWidthMm;
                var minimum = narrowRoads ? limits.NarrowRoadMinimum : limits.Minimum;
                if (!IsWideEnough(axes[i], axes[j], minimum, limits.ToleranceMm))
                {
                    return (axes[i].SegmentId, axes[j].SegmentId);
                }
            }
        }

        return null;
    }

    private static bool IsWideEnough(BranchAxis first, BranchAxis second, IntegerAngle minimum, int toleranceMm)
    {
        var node = first.Node;
        if (minimum.CompareBetween(node, first.Heading, second.Heading) >= 0)
        {
            return true;
        }

        var turn = Predicates.Orientation(node, first.Heading, second.Heading);

        return turn != 0
            && minimum.CompareBetween(node, first.Opened(-turn, toleranceMm), second.Opened(turn, toleranceMm)) >= 0;
    }

    // Sorted by segment identifier.
    private static BranchAxis[] AxesOf(Mm2 node, ReadOnlySpan<JunctionBranch> branches)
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

    private static BranchAxis[] AnticlockwiseFromLowest(Mm2 node, BranchAxis[] axes)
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

    // The corner from the left edge of a branch to the right edge of the next one anticlockwise.
    private static Corner? Between(BranchAxis axis, BranchAxis next, JunctionShape shape)
    {
        var turn = Predicates.Orientation(axis.Node, axis.Heading, next.Heading);
        var dot = Predicates.Dot(axis.Node, axis.Heading, next.Heading);
        if (turn == 0 && dot > 0)
        {
            return null;
        }

        // In line, or so nearly that the edges only meet far behind the node: one width tapers into the other.
        var taper = Math.Abs(axis.WidthMm - next.WidthMm) / 2;
        var straight = new Corner(taper, taper, 0);
        var opening = new Opening(
            (Int128)axis.HeadingLength * next.HeadingLength,
            dot,
            Int128.Abs(Predicates.Cross(axis.Node, axis.Heading, next.Heading)));
        if (IsInLine(opening, Math.Max(axis.WidthMm, next.WidthMm), shape))
        {
            return straight;
        }

        if (turn < 0)
        {
            return AroundTheNode(opening, axis.WidthMm, next.WidthMm);
        }

        // How far along each edge both meet: (other half width + own half width * cos) / sin.
        var reach = MeetingDistance(opening, axis.WidthMm, next.WidthMm);
        var nextReach = MeetingDistance(opening, next.WidthMm, axis.WidthMm);

        return Int128.Min(reach, nextReach) < -shape.MaxTangentMm
            ? straight
            : WithFillet(new(reach, nextReach, 0), opening, shape);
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

    private static JunctionPieces Assemble(long nodeId, BranchAxis[] axes, Corner[] corners, long[] cuts)
    {
        var vertices = new SharedVertexList();
        var pieces = new List<JunctionPiece>(axes.Length + 1);
        var platform = PlatformRing(axes, corners, cuts);
        if (HasArea(platform))
        {
            pieces.Add(new(nodeId, JunctionPieceKind.Platform, vertices.Contour(platform)));
        }

        for (var i = 0; i < axes.Length; i++)
        {
            var strip = vertices.Contour(StripRing(axes[i], cuts[i]));
            pieces.Add(new(axes[i].SegmentId, JunctionPieceKind.Strip, strip));
        }

        pieces.Sort(static (first, second) => (first.Id, first.Kind).CompareTo((second.Id, second.Kind)));
        var outline = vertices.Border(pieces.ConvertAll(static piece => piece.Contour.ToArray()));

        return new(vertices.ToArray(), [.. pieces], outline);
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
        axis.AddEdge(ring, cut, axis.Length, BranchSide.Right);
        axis.AddEdge(ring, axis.Length, cut, BranchSide.Left);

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

    // How far from the node the corner ends on each of its two edges, and the bulge of its arc.
    private readonly record struct Corner(Int128 Reach, Int128 NextReach, int SagittaMm);
}

/// <summary>The sign of the offset to the left of the way out of a node.</summary>
internal enum BranchSide
{
    Right = -1,
    Left = 1,
}

/// <summary>A branch seen from its node: the way it leaves and its sampled axis, with whole lengths.</summary>
internal sealed class BranchAxis
{
    private readonly Mm2[] _axis;
    private readonly long[] _lengths;
    private Mm2? _sharedRightStart;

    public BranchAxis(Mm2 node, JunctionBranch branch)
    {
        Node = node;
        SegmentId = branch.SegmentId;
        WidthMm = branch.WidthMm;
        Heading = HeadingOf(node, branch);
        HeadingLength = LengthBetween(node, Heading);

        _axis = new Mm2[ArcSampling.ChordCount(node, branch.End, branch.SagittaMm) + 1];
        ArcSampling.WriteVertices(node, branch.End, branch.SagittaMm, _axis);
        _lengths = new long[_axis.Length];
        for (var i = 1; i < _axis.Length; i++)
        {
            _lengths[i] = _lengths[i - 1] + LengthBetween(_axis[i - 1], _axis[i]);
        }
    }

    public Mm2 Node { get; }

    public long SegmentId { get; }

    public int WidthMm { get; }

    /// <summary>A point on the tangent at the node, about a chord away: the end itself for a line.</summary>
    public Mm2 Heading { get; }

    public long HeadingLength { get; }

    public long Length => _lengths[^1];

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

    /// <summary>Half a width to one side of the axis. Up to the node, along the tangent, also behind it.</summary>
    public Mm2 PointAt(long distance, BranchSide side)
    {
        if (distance == 0 && side == BranchSide.Right && _sharedRightStart is { } shared)
        {
            return shared;
        }

        if (distance <= 0)
        {
            return Offset((Node.X, Node.Z), WayAt(0), distance, side);
        }

        if (distance >= Length)
        {
            return Offset((_axis[^1].X, _axis[^1].Z), WayAt(_axis.Length - 1), 0, side);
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
            (a.X + (((double)b.X - a.X) * fraction), a.Z + (((double)b.Z - a.Z) * fraction)), way, 0, side);
    }

    // The way of the road at a vertex of its axis: the tangent at the node, the last chord at the end and the
    // mean of the two chords that meet at any other.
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

        return Normalised(before.X + after.X, before.Z + after.Z);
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

    private static (double X, double Z) Normalised(double x, double z)
    {
        var length = DetMath.Sqrt((x * x) + (z * z));

        return (x / length, z / length);
    }

    private Mm2 Offset((double X, double Z) from, (double X, double Z) way, long along, BranchSide side)
    {
        var across = (int)side * (WidthMm / 2.0);

        // South is +Z, so the left of a way (x, z) is (z, -x).
        return new(
            GeoRound.ToInt32(from.X + (way.X * along) + (way.Z * across)),
            GeoRound.ToInt32(from.Z + (way.Z * along) - (way.X * across)));
    }
}
