using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>Why a junction cannot be built: a stable reason code and its two whole parameters.</summary>
/// <param name="First">
/// The first segment of a narrow angle, the first node of a pair too close or the number of branches.
/// Zero for an overlap.
/// </param>
/// <param name="Second">
/// The second segment, the second node or the maximum number of branches. Zero for an overlap.
/// </param>
public readonly record struct JunctionCause(string Reason, long First, long Second);

/// <summary>A point of the curve: how far apart two junctions of roads that wide must be to stay two.</summary>
public readonly record struct JunctionDistancePoint(int WidthMm, int DistanceMm);

/// <summary>
/// The minimum distance between two junctions by the width of their roads: linear between the points of
/// data/ and level beyond the first and the last. Immutable.
/// </summary>
public sealed class JunctionDistanceCurve
{
    private readonly JunctionDistancePoint[] _points;

    /// <exception cref="ArgumentException">No points, or widths that do not increase.</exception>
    public JunctionDistanceCurve(ReadOnlySpan<JunctionDistancePoint> points)
    {
        if (points.IsEmpty)
        {
            throw new ArgumentException("The curve has at least one point.", nameof(points));
        }

        for (var i = 1; i < points.Length; i++)
        {
            if (points[i].WidthMm <= points[i - 1].WidthMm)
            {
                throw new ArgumentException("The widths of the curve increase.", nameof(points));
            }
        }

        _points = points.ToArray();
    }

    public ReadOnlySpan<JunctionDistancePoint> Points => _points;

    /// <summary>For two junctions whose widest roads are these: the mean of their two distances.</summary>
    public long Between(int firstWidthMm, int secondWidthMm) => (At(firstWidthMm) + At(secondWidthMm)) / 2;

    private long At(int widthMm)
    {
        var above = 0;
        while (above < _points.Length && _points[above].WidthMm <= widthMm)
        {
            above++;
        }

        if (above == 0 || above == _points.Length)
        {
            return _points[Math.Max(above - 1, 0)].DistanceMm;
        }

        var (from, to) = (_points[above - 1], _points[above]);

        return from.DistanceMm
            + ((long)(widthMm - from.WidthMm) * (to.DistanceMm - from.DistanceMm) / (to.WidthMm - from.WidthMm));
    }
}

/// <summary>The limits of a junction, taken from data/ and converted by the caller (ADR-0016 D4).</summary>
public readonly record struct JunctionLimits(
    JunctionAngleLimits Angles, int MaxBranches, int MinNodeSpacingMm, JunctionDistanceCurve MinDistance)
{
    public const string AngleReason = "junction_angle";

    public const string BranchesReason = "junction_branches";

    public const string NodeSpacingReason = "node_spacing";

    public const string OverlapReason = "overlap";

    /// <summary>
    /// The first pair of segments, by identifier, whose branches are closer than their minimum angle, or null.
    /// A pair that opening each end by the tolerance would bring up to the minimum is allowed, because no end
    /// on the grid is exactly at 30 or 20 degrees.
    /// </summary>
    /// <exception cref="ArgumentException">The branches that <see cref="JunctionBuilder"/> rejects.</exception>
    public JunctionCause? CheckAngles(Mm2 node, ReadOnlySpan<JunctionBranch> branches)
    {
        var axes = JunctionBuilder.AxesOf(node, branches);
        for (var i = 0; i < axes.Length; i++)
        {
            for (var j = i + 1; j < axes.Length; j++)
            {
                if (!IsWideEnough(axes[i], axes[j]))
                {
                    return new(AngleReason, axes[i].SegmentId, axes[j].SegmentId);
                }
            }
        }

        return null;
    }

    public JunctionCause? CheckBranchCount(int count) =>
        count > MaxBranches ? new(BranchesReason, count, MaxBranches) : null;

    /// <summary>The first pair of nodes, by identifier, closer than the minimum spacing, or null.</summary>
    public JunctionCause? CheckNodeSpacing(ReadOnlySpan<JunctionNode> nodes)
    {
        var sorted = nodes.ToArray();
        Array.Sort(sorted, static (first, second) => first.Id.CompareTo(second.Id));
        var minimum = (long)MinNodeSpacingMm * MinNodeSpacingMm;
        for (var i = 0; i < sorted.Length; i++)
        {
            for (var j = i + 1; j < sorted.Length; j++)
            {
                var (from, to) = (sorted[i].Position, sorted[j].Position);
                if (Predicates.Dot(from, to, to) < minimum)
                {
                    return new(NodeSpacingReason, sorted[i].Id, sorted[j].Id);
                }
            }
        }

        return null;
    }

    private bool IsWideEnough(BranchAxis first, BranchAxis second)
    {
        var narrowRoads = Math.Max(first.WidthMm, second.WidthMm) <= Angles.NarrowRoadMaxWidthMm;
        var minimum = narrowRoads ? Angles.NarrowRoadMinimum : Angles.Minimum;
        var node = first.Node;
        if (minimum.CompareBetween(node, first.Heading, second.Heading) >= 0)
        {
            return true;
        }

        var turn = Predicates.Orientation(node, first.Heading, second.Heading);
        var tolerance = Angles.ToleranceMm;

        return turn != 0
            && minimum.CompareBetween(node, first.Opened(-turn, tolerance), second.Opened(turn, tolerance)) >= 0;
    }
}
