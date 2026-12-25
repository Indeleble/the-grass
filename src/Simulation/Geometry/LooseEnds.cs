using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Geometry;

/// <summary>
/// A junction with roads that end loose before their corners do (story herramientas-de-trazado 079b-4). The platform
/// takes them up to their end: the rounding shrinks to what fits, an end that the road beside it covers in part stops at
/// the edge of that road, and one it covers whole has no edge of its own. Where two of them cross at their ends the
/// platform keeps the tips of both.
/// </summary>
internal static class LooseEnds
{
    public static JunctionDraft? Prepare(
        long platformId, BranchAxis[] ring, JunctionShape shape, int innerHalfWidthMm, out string? reason)
    {
        var all = ring;
        var hidden = new List<BranchAxis>();
        while (ring.Length > 1)
        {
            var onTop = OnTopOf(ring, shape.ToleranceMm);
            if (JunctionBuilder.CornersOf(ring, onTop, shape, innerHalfWidthMm) is not { } corners)
            {
                reason = JunctionLimits.AngleReason;

                return null;
            }

            var ends = EndsOf(ring, corners);
            var covered = Array.FindIndex(ends, end => end is { IsCovered: true });
            if (covered < 0)
            {
                return DraftOf(platformId, (ring, onTop, corners, ends), [.. hidden], shape.ToleranceMm, out reason);
            }

            ring[covered].TakeWhole();
            hidden.Add(ring[covered]);
            ring = [.. ring[..covered], .. ring[(covered + 1)..]];
        }

        return AloneOver(platformId, ring[0], all, shape.ToleranceMm, out reason);
    }

    // The only road left with an edge of its own starts at the node, and the platform is what the hidden ones cover behind
    // it. Null when they leave other nodes, which one road cannot cover.
    private static JunctionDraft? AloneOver(
        long platformId, BranchAxis road, BranchAxis[] all, int toleranceMm, out string? reason)
    {
        reason = Array.Exists(all, axis => axis.Node != road.Node) ? JunctionLimits.OverlapReason : null;
        if (reason is not null)
        {
            return null;
        }

        var own = Array.IndexOf(all, road);
        BranchAxis[] hidden = [.. all[(own + 1)..], .. all[..own]];
        var behind = Array.ConvertAll(hidden, axis => axis.PointAt(
            0, Predicates.Orientation(road.Node, road.Heading, axis.Heading) > 0 ? BranchSide.Left : BranchSide.Right));

        return new(platformId, [road], [false], [new(0, 0, 0) { Between = behind }], [0], toleranceMm) { Hidden = hidden };
    }

    private static JunctionDraft? DraftOf(
        long platformId, (BranchAxis[] Axes, bool[] OnTop, Corner[] Corners, LooseEnd?[] Ends) ring, BranchAxis[] hidden,
        int toleranceMm, out string? reason)
    {
        for (var i = 0; i < ring.Axes.Length; i++)
        {
            if (ring.Ends[i] is { } end && FarthestOn(ring.Corners, i) == ring.Axes[i].Length)
            {
                ring.Axes[i].TakeWhole();
                ring.Axes[i].ShareBorder(BranchSide.Right, (ring.Axes[i].Length, ring.Axes[i].Length), [end.Right], continues: false);
                ring.Axes[i].ShareBorder(BranchSide.Left, (ring.Axes[i].Length, ring.Axes[i].Length), [end.Left], continues: false);
            }
        }

        for (var i = 0; i < ring.Axes.Length; i++)
        {
            ring.Corners[i] = RoundTheStarts(ring.Corners[i], ring.Axes[i], ring.Axes[(i + 1) % ring.Axes.Length], [.. ring.Axes, .. hidden]);
        }

        var cuts = JunctionBuilder.Cuts(ring.Axes, ring.Corners);
        reason = cuts is null ? JunctionLimits.OverlapReason : null;
        if (cuts is null)
        {
            return null;
        }

        SideBySideRoads.LevelCuts(ring.Axes, ring.OnTop, cuts);

        return new(platformId, ring.Axes, ring.OnTop, ring.Corners, cuts, toleranceMm) { Hidden = hidden };
    }

    // A corner that goes straight from one edge to the other may leave out where a road beside them starts: then it goes
    // round it.
    private static Corner RoundTheStarts(Corner corner, BranchAxis axis, BranchAxis next, BranchAxis[] all)
    {
        if (corner is not { Between: null, SagittaMm: 0 } || axis.Node != next.Node)
        {
            return corner;
        }

        var (start, end) = (axis.PointAt((long)corner.Reach, BranchSide.Left), next.PointAt((long)corner.NextReach, BranchSide.Right));
        var left = new List<Mm2>();
        foreach (var other in Array.FindAll(all, other => other.Node == axis.Node))
        {
            left.Add(other.PointAt(0, BranchSide.Right));
            left.Add(other.PointAt(0, BranchSide.Left));
        }

        left.RemoveAll(point => Predicates.Orientation(start, end, point) >= 0
            || Predicates.Dot(start, end, point) <= 0 || Predicates.Dot(end, start, point) <= 0);
        left.Sort((one, other) => Predicates.Dot(start, end, one).CompareTo(Predicates.Dot(start, end, other)));

        return left.Count == 0 ? corner : corner with { Between = [.. left] };
    }

    // A road that ends loose has its own corners also where it runs on top of another one: it may be too short for a
    // border between both.
    private static bool[] OnTopOf(BranchAxis[] ring, int toleranceMm)
    {
        var onTop = new bool[ring.Length];
        for (var i = 0; i < ring.Length; i++)
        {
            var next = ring[(i + 1) % ring.Length];
            onTop[i] = !ring[i].EndsLoose && !next.EndsLoose && SideBySideRoads.AreOnTop(ring[i], next, toleranceMm);
        }

        return onTop;
    }

    // The end of each loose road, with the corners that would pass it brought back to it.
    private static LooseEnd?[] EndsOf(BranchAxis[] ring, Corner[] corners)
    {
        var ends = Array.ConvertAll(ring, axis => axis.EndsLoose
            ? new LooseEnd(axis.PointAt(axis.Length, BranchSide.Right), axis.PointAt(axis.Length, BranchSide.Left))
            : (LooseEnd?)null);
        for (var i = 0; i < ring.Length; i++)
        {
            FitCorner(ring, corners, ends, i);
        }

        return ends;
    }

    // Brings the corner after a road back to the ends of the loose ones beside it, and those ends to its edges.
    private static void FitCorner(BranchAxis[] ring, Corner[] corners, LooseEnd?[] ends, int i)
    {
        var j = (i + 1) % ring.Length;
        corners[i] = WithLessRounding(corners[i], ring[i], ring[j]);
        if (ends[i] is { } first && ends[j] is { } second
            && TipsOf((ring[i], first), (ring[j], second), corners[i]) is { } tips)
        {
            corners[i] = new(ring[i].Length, ring[j].Length, 0) { Between = tips };
            ends[i] = first with { Left = tips[0] };
            ends[j] = second with { Right = tips[^1] };
        }
        else if (ends[i] is { } end && corners[i].Reach > ring[i].Length
            && end.MeetingWith(ring[j], BranchSide.Right, corners[i].NextReach) is { } meeting)
        {
            corners[i] = new(ring[i].Length, meeting.Along, 0);
            ends[i] = end with { Left = meeting.OfThis };
        }
        else if (ends[j] is { } nextEnd && corners[i].NextReach > ring[j].Length
            && nextEnd.MeetingWith(ring[i], BranchSide.Left, corners[i].Reach) is { } nextMeeting)
        {
            corners[i] = new(nextMeeting.Along, ring[j].Length, 0);
            ends[j] = nextEnd with { Right = nextMeeting.OfThis };
        }
    }

    // Two loose roads whose ends cross: each one has a tip past the end of the other. The border goes along the end of the
    // first one to the edge of the second, round the tip of the second to where the ends cross, and round the tip of the
    // first one back to the end of the second. Null when the ends do not cross.
    private static Mm2[]? TipsOf(
        (BranchAxis Axis, LooseEnd End) first, (BranchAxis Axis, LooseEnd End) second, Corner corner)
    {
        if (corner.Reach <= first.Axis.Length || corner.NextReach <= second.Axis.Length
            || first.End.CrossingWith(second.End) is not { } crossing
            || first.End.MeetingWith(second.Axis, BranchSide.Right, corner.NextReach) is not { } onSecond
            || second.End.MeetingWith(first.Axis, BranchSide.Left, corner.Reach) is not { } onFirst)
        {
            return null;
        }

        var ofSecond = new List<Mm2>();
        second.Axis.AddEdge(ofSecond, onSecond.Along, second.Axis.Length, BranchSide.Right);
        var ofFirst = new List<Mm2>();
        first.Axis.AddEdge(ofFirst, onFirst.Along, first.Axis.Length, BranchSide.Left);
        Mm2[] back = second.End.TipWithin([.. ofFirst, crossing], BranchSide.Left);
        Array.Reverse(back);
        Mm2[] tips = [.. first.End.TipWithin([.. ofSecond, crossing], BranchSide.Right), .. back];

        return (first.End with { Left = tips[0] }).IsCovered || (second.End with { Right = tips[^1] }).IsCovered ? null : tips;
    }

    // An arc between the same two edges is smaller by as much as its tangents are shorter.
    private static Corner WithLessRounding(Corner corner, BranchAxis axis, BranchAxis next)
    {
        var over = Int128.Max(
            axis.EndsLoose ? corner.Reach - axis.Length : 0, next.EndsLoose ? corner.NextReach - next.Length : 0);
        var back = Int128.Clamp(over, 0, corner.Tangent);
        if (back == 0)
        {
            return corner;
        }

        var left = corner.Tangent - back;

        return new(corner.Reach - back, corner.NextReach - back, (int)(corner.SagittaMm * left / corner.Tangent), left);
    }

    private static Int128 FarthestOn(Corner[] corners, int branch) =>
        Int128.Max(corners[(branch + corners.Length - 1) % corners.Length].NextReach, corners[branch].Reach);

    /// <summary>The two corners of the end of a loose road, seen from its node.</summary>
    /// <param name="Right">On its right edge, or where the edge of the road on that side crosses its end.</param>
    private readonly record struct LooseEnd(Mm2 Right, Mm2 Left)
    {
        private readonly Mm2 _ownRight = Right;
        private readonly Mm2 _ownLeft = Left;

        // Whether the roads at both sides go past each other on the end.
        public bool IsCovered => Predicates.Dot(_ownRight, _ownLeft, Left) < Predicates.Dot(_ownRight, _ownLeft, Right);

        // How far along that edge of the other road it gets level with this end, and the point there; null when it ends
        // before. South is +Z, so a point ahead of the line from the right corner to the left one gives a positive product.
        public (long Along, Mm2 OfThis)? MeetingWith(BranchAxis other, BranchSide side, Int128 cornerMm)
        {
            var far = (long)Int128.Min(cornerMm, other.Length);
            if (!IsLevel(other.PointAt(far, side)))
            {
                return null;
            }

            // No farther behind its node than both roads are wide: there the end is covered whole.
            var near = -(long)BranchAxis.LengthBetween(_ownRight, _ownLeft) - other.WidthMm;
            if (IsLevel(other.PointAt(near, side)))
            {
                // Square to this road or leaning back, it is never behind the end: the corner of the end, which that
                // road covers or has behind it, goes straight to that edge.
                var own = side == BranchSide.Right ? _ownLeft : _ownRight;

                return (Math.Min(other.DistanceAlong(own), other.Length), own);
            }

            while (near + 1 < far)
            {
                var middle = near + ((far - near) / 2);
                (near, far) = IsLevel(other.PointAt(middle, side)) ? (near, middle) : (middle, far);
            }

            return (far, other.PointAt(far, side));
        }

        // Where this end crosses the other one, each of them from side to side; null when they do not.
        public Mm2? CrossingWith(LooseEnd other)
        {
            var (right, left) = other.SidesOf(this);
            var (otherRight, otherLeft) = SidesOf(other);
            if (Math.Sign(right) * Math.Sign(left) >= 0 || Math.Sign(otherRight) * Math.Sign(otherLeft) >= 0)
            {
                return null;
            }

            return Between(_ownRight, _ownLeft, right, (Int128)right - left);
        }

        // The tip of the road on that side, from its edge to where both ends cross. The part of it past the line of this
        // edge is left out, as it is where both roads go on: then the border goes along that line instead.
        public Mm2[] TipWithin(Mm2[] tip, BranchSide side)
        {
            var (corner, across) = side == BranchSide.Right ? (_ownRight, _ownLeft) : (_ownLeft, _ownRight);
            var within = Array.FindIndex(tip, point => Predicates.Dot(corner, across, point) >= 0);
            if (within <= 0)
            {
                return tip;
            }

            var (outside, inside) = (
                Predicates.Dot(corner, across, tip[within - 1]), Predicates.Dot(corner, across, tip[within]));

            return [corner, Between(tip[within - 1], tip[within], outside, (Int128)outside - inside), .. tip[within..]];
        }

        // The point that part of the way from one to the other.
        private static Mm2 Between(Mm2 from, Mm2 to, Int128 part, Int128 whole) => new(
            Exact.ToGrid(from.X + Exact.Rounded(((Int128)to.X - from.X) * part, whole)),
            Exact.ToGrid(from.Z + Exact.Rounded(((Int128)to.Z - from.Z) * part, whole)));

        // How far ahead of this end both corners of the other one are, by the length of this one.
        private (long Right, long Left) SidesOf(LooseEnd other) => (
            Predicates.Cross(_ownRight, _ownLeft, other._ownRight), Predicates.Cross(_ownRight, _ownLeft, other._ownLeft));

        private bool IsLevel(Mm2 point) => Predicates.Cross(_ownRight, _ownLeft, point) >= 0;
    }
}
