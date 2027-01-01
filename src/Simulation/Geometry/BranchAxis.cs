using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Geometry;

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
        GoesOn = !branch.Continuation.IsEmpty;
        EndsLoose = branch.EndsLoose;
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

    /// <summary>Whether it has a continuation past its first line or arc.</summary>
    public bool GoesOn { get; }

    /// <summary>Whether no other road joins it at its end.</summary>
    public bool EndsLoose { get; }

    /// <summary>Whether the platform of its junction takes it up to its loose end, so that it has no strip.</summary>
    public bool IsTakenWhole { get; private set; }

    public long SegmentId { get; }

    public int WidthMm { get; }

    /// <summary>A point on the tangent at the node, about a chord away: the end itself for a line.</summary>
    public Mm2 Heading { get; }

    public long HeadingLength { get; }

    public long Length => _lengths[^1];

    /// <summary>
    /// How far the road goes before it bends: its first line and those in line with it. A line is in line when it
    /// is no farther from the prolongation of the first one than rounding the ends of that one may put it.
    /// </summary>
    public long StraightLength(int roundingMm)
    {
        var last = 0;
        while (last < _isLine.Length && _isLine[last] && IsAhead(_axis[last + 1], roundingMm))
        {
            last++;
        }

        return _lengths[last];
    }

    private bool IsAhead(Mm2 vertex, int roundingMm) =>
        Predicates.Dot(Node, Heading, vertex) > 0
        && Int128.Abs(Predicates.Cross(Node, Heading, vertex))
            <= (Int128)roundingMm * Math.Max(HeadingLength, LengthBetween(Node, vertex));

    /// <summary>
    /// How far this junction may shape the road: just short of where the one at its other end cuts it, so that
    /// a step there stays off that cut.
    /// </summary>
    public long Limit => _farEnd is { } far ? Length - far.Cut - far.ShortMm : Length;

    /// <summary>Whether it reaches the node the other one leaves.</summary>
    public bool EndsOn(BranchAxis other) => _axis[^1] == other.Node;

    /// <summary>Whether the cuts of the junctions at both its ends leave road between them.</summary>
    public bool HasRoomFor(long cut, long farCut, int shortMm) => Length - farCut - shortMm > cut;

    /// <summary>
    /// Tells the road that it ends on another junction, which sees it as <paramref name="far"/>. There must be
    /// room for both cuts.
    /// </summary>
    public void JoinFarEnd(BranchAxis far, long farCut, int shortMm) => _farEnd = (far, farCut, shortMm);

    /// <summary>Whether the junction at the other end takes the road over at that distance.</summary>
    public bool ReachesFarCut(long distance, int toleranceMm) =>
        _farEnd is not null && Limit <= distance + toleranceMm;

    /// <summary>Says that the platform takes the road up to its loose end.</summary>
    public void TakeWhole() => IsTakenWhole = true;

    /// <summary>Whether the point is on the road, or no farther than the margin from its edges.</summary>
    public bool Covers(Mm2 point, int marginMm) => AxisQueries.ClosestPointOnAxis(
        point, [new(SegmentId, _axis)], (WidthMm / 2) + marginMm) is not null;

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
        && !IsTakenWhole
        && !other.IsTakenWhole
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
        AddVertices(ring, from, to, side);
        ring.Add(PointAt(to, side));
    }

    // The vertices of the edge strictly between the two distances.
    private void AddVertices(List<Mm2> ring, long from, long to, BranchSide side)
    {
        var step = from < to ? 1 : -1;
        for (var i = step > 0 ? 1 : _axis.Length - 2; i > 0 && i < _axis.Length - 1; i += step)
        {
            if (_lengths[i] > Math.Min(from, to) && _lengths[i] < Math.Max(from, to))
            {
                ring.Add(PointAt(_lengths[i], side));
            }
        }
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
    /// Gives one side of the strip a border shared with a road on top of this one: these points, from the cut to
    /// the end, instead of the edge. A road that continues goes on along its edge from there.
    /// </summary>
    public void ShareBorder(BranchSide side, (long Cut, long End) stretch, Mm2[] points, bool continues)
    {
        if (side == BranchSide.Right)
        {
            _rightBorder = new(stretch.Cut, stretch.End, points, continues);
        }
        else
        {
            _leftBorder = new(stretch.Cut, stretch.End, points, continues);
        }
    }

    /// <summary>One side of the strip, from the cut outwards.</summary>
    public void AddSide(List<Mm2> ring, long cut, BranchSide side)
    {
        if (_farEnd is { } far && (HasBorder || far.Road.HasBorder))
        {
            AddSharedStretch(ring, cut, side, far);
        }
        else if (BorderOn(side) is { } border)
        {
            ring.AddRange(border.Points);
            if (border.Continues)
            {
                AddVertices(ring, border.End, Length, side);
                ring.Add(PointAt(Length, side));
            }
        }
        else
        {
            AddEdge(ring, cut, Length, side);
        }
    }

    private bool HasBorder => _rightBorder is not null || _leftBorder is not null;

    // Between the two cuts both junctions list the same points: what each one puts there, from its own end. Then
    // comes the far end of a road that goes on.
    private void AddSharedStretch(
        List<Mm2> ring, long cut, BranchSide side, (BranchAxis Road, long Cut, int ShortMm) far)
    {
        ring.AddRange(OwnPoints(cut, side));
        var continues = BorderOn(side)?.Continues ?? true;
        if (continues)
        {
            AddVertices(ring, EndOfOwn(cut, side), Length - far.Road.EndOfOwn(far.Cut, Opposite(side)), side);
        }

        var theirs = far.Road.OwnPoints(far.Cut, Opposite(side));
        for (var i = theirs.Length - 1; i >= 0; i--)
        {
            ring.Add(theirs[i]);
        }

        if (continues && far.Cut > 0)
        {
            AddVertices(ring, Length - far.Cut, Length, side);
            ring.Add(PointAt(Length, side));
        }
    }

    // Where the points this junction puts on that side end.
    private long EndOfOwn(long cut, BranchSide side) => BorderOn(side)?.End ?? cut;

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
        var way = _isLine[from]
            ? WayOnLine(from, distance)
            : Between(WayAt(from), WayAt(from + 1), fraction);

        return Offset(
            (a.X + (((double)b.X - a.X) * fraction), a.Z + (((double)b.Z - a.Z) * fraction)), way, 0, toLeft);
    }

    // Along a line the way is its own, so that a cut is square to it and the edges parallel. Only where the road bends
    // into another line does it turn, within the stretch the bend moves the inside edge back by, twice over so that
    // the edge never folds back.
    private (double X, double Z) WayOnLine(int chord, long distance)
    {
        var line = Unit(_axis[chord], _axis[chord + 1]);
        var (start, end) = (WayAt(chord), WayAt(chord + 1));
        var (turnAtStart, turnAtEnd) = (TurnLength(line, start), TurnLength(line, end));

        // On a line too short for both turns each takes its share.
        var share = Math.Min(1, (_lengths[chord + 1] - _lengths[chord]) / Math.Max(turnAtStart + turnAtEnd, 1));
        var (fromStart, toEnd) = (distance - _lengths[chord], _lengths[chord + 1] - distance);
        if (fromStart < turnAtStart * share)
        {
            return Between(start, line, fromStart / (turnAtStart * share));
        }

        return toEnd < turnAtEnd * share ? Between(end, line, toEnd / (turnAtEnd * share)) : line;
    }

    // Twice half a width by the sine of the turn from one way to the other.
    private double TurnLength((double X, double Z) line, (double X, double Z) way) =>
        WidthMm * Math.Abs((line.X * way.Z) - (line.Z * way.X));

    // The way turns evenly from one to the other, so that the edge on the inside of a curve never folds back.
    private static (double X, double Z) Between((double X, double Z) from, (double X, double Z) to, double fraction) =>
        Normalised(from.X + ((to.X - from.X) * fraction), from.Z + ((to.Z - from.Z) * fraction));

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

    private readonly record struct Border(long Cut, long End, Mm2[] Points, bool Continues);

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
