using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Geometry;

/// <summary>
/// A junction with roads that end loose before their corners do (story herramientas-de-trazado 079b-4). The platform
/// takes them up to their end: the rounding shrinks to what fits, an end that the road beside it covers in part stops at
/// the edge of that road, and one it covers whole has no edge of its own.
/// </summary>
internal static class LooseEnds
{
    public static JunctionDraft? Prepare(
        long platformId, BranchAxis[] ring, JunctionShape shape, int innerHalfWidthMm, out string? reason)
    {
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

        reason = JunctionLimits.OverlapReason;

        return null;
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

        var cuts = JunctionBuilder.Cuts(ring.Axes, ring.Corners);
        reason = cuts is null ? JunctionLimits.OverlapReason : null;
        if (cuts is null)
        {
            return null;
        }

        SideBySideRoads.LevelCuts(ring.Axes, ring.OnTop, cuts);

        return new(platformId, ring.Axes, ring.OnTop, ring.Corners, cuts, toleranceMm) { Hidden = hidden };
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
            var j = (i + 1) % ring.Length;
            corners[i] = WithLessRounding(corners[i], ring[i], ring[j]);
            if (ends[i] is { } end && corners[i].Reach > ring[i].Length
                && end.MeetingWith(ring[j], BranchSide.Right, corners[i].NextReach) is { } along)
            {
                corners[i] = new(ring[i].Length, along, 0);
                ends[i] = end with { Left = ring[j].PointAt(along, BranchSide.Right) };
            }
            else if (ends[j] is { } nextEnd && corners[i].NextReach > ring[j].Length
                && nextEnd.MeetingWith(ring[i], BranchSide.Left, corners[i].Reach) is { } alongOwn)
            {
                corners[i] = new(alongOwn, ring[j].Length, 0);
                ends[j] = nextEnd with { Right = ring[i].PointAt(alongOwn, BranchSide.Left) };
            }
        }

        return ends;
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

        // Whether the roads at both sides leave nothing of the end between them.
        public bool IsCovered => Predicates.Dot(_ownRight, _ownLeft, Left) <= Predicates.Dot(_ownRight, _ownLeft, Right);

        // How far along that edge of the other road it gets level with this end; null when it ends before. South is +Z, so
        // a point ahead of the line from the right corner to the left one gives a positive product.
        public long? MeetingWith(BranchAxis other, BranchSide side, Int128 cornerMm)
        {
            var far = (long)Int128.Min(cornerMm, other.Length);
            if (!IsLevel(other.PointAt(far, side)))
            {
                return null;
            }

            // No farther behind its node than both roads are wide: there the end is covered whole.
            var near = -(long)BranchAxis.LengthBetween(_ownRight, _ownLeft) - other.WidthMm;
            while (near + 1 < far)
            {
                var middle = near + ((far - near) / 2);
                (near, far) = IsLevel(other.PointAt(middle, side)) ? (near, middle) : (middle, far);
            }

            return far;
        }

        private bool IsLevel(Mm2 point) => Predicates.Cross(_ownRight, _ownLeft, point) >= 0;
    }
}
