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
