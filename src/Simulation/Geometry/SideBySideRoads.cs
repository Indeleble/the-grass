using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>
/// Straight roads out of different nodes of a fused junction that run the same way on top of each other. They
/// make one wider carriageway, split down the middle of what they share so that each segment keeps its strip.
/// </summary>
internal static class SideBySideRoads
{
    // Technical value: what rounding both ends of two parallel roads to the grid may open between them, in
    // geometric tolerances.
    internal const int RoundingInTolerances = 3;

    /// <summary>For each road of the ring, whether the next one is on top of it.</summary>
    public static bool[] OnTopOf(BranchAxis[] ring, int toleranceMm)
    {
        var onTop = new bool[ring.Length];
        for (var i = 0; i < ring.Length; i++)
        {
            onTop[i] = AreOnTop(ring[i], ring[(i + 1) % ring.Length], toleranceMm);
        }

        return onTop;
    }

    /// <summary>
    /// Whether the next road anticlockwise lies on the left of this one, touching or covering part of it, with
    /// each of the two sticking out on its own side.
    /// </summary>
    public static bool AreOnTop(BranchAxis axis, BranchAxis next, int toleranceMm)
    {
        if (axis.Node == next.Node || !axis.IsStraight || !next.IsStraight)
        {
            return false;
        }

        var twiceOffset = 2 * LeftOf(axis, next.Node);

        return AreParallel(axis, next, toleranceMm)
            && twiceOffset > Math.Abs(axis.WidthMm - next.WidthMm)
            && twiceOffset <= axis.WidthMm + next.WidthMm;
    }

    /// <summary>Whether both leave their nodes the same way, but for the rounding of their ends to the grid.</summary>
    public static bool AreParallel(BranchAxis axis, BranchAxis next, int toleranceMm)
    {
        var (x, z) = WayOf(axis);
        var (nextX, nextZ) = WayOf(next);
        var apart = Int128.Abs(((Int128)x * nextZ) - ((Int128)z * nextX));

        return ((Int128)x * nextX) + ((Int128)z * nextZ) > 0
            && apart <= (Int128)RoundingInTolerances * toleranceMm * Math.Max(axis.HeadingLength, next.HeadingLength);
    }

    /// <summary>
    /// The corner of two roads out of different nodes, no nearer to them than the edge of the road between the nodes: the
    /// platform takes that road whole. Where the corner has to move out it goes straight across.
    /// </summary>
    public static Corner ClearOfTheRoadBetween(Corner corner, BranchAxis axis, BranchAxis next, int innerHalfWidthMm)
    {
        var way = ((long)next.Node.X - axis.Node.X, (long)next.Node.Z - axis.Node.Z);
        var length = BranchAxis.LengthBetween(axis.Node, next.Node);
        var reach = LevelWithTheRoadBetween(axis, BranchSide.Left, way, length, innerHalfWidthMm) ?? corner.Reach;
        var nextReach = LevelWithTheRoadBetween(next, BranchSide.Right, way, length, innerHalfWidthMm) ?? corner.NextReach;

        return corner.Reach >= reach && corner.NextReach >= nextReach
            ? corner
            : new(Int128.Max(corner.Reach, reach), Int128.Max(corner.NextReach, nextReach), 0);
    }

    // How far along the road its edge gets past the edge of the one between the nodes, which has the corner on its right.
    // Null when the road leaves it at less than half a right angle: there it runs beside it rather than off it.
    private static Int128? LevelWithTheRoadBetween(
        BranchAxis road, BranchSide side, (long X, long Z) way, long length, int innerHalfWidthMm)
    {
        var (x, z) = WayOf(road);
        var along = ((Int128)x * way.X) + ((Int128)z * way.Z);
        var off = ((Int128)z * way.X) - ((Int128)x * way.Z);
        var tilt = (side == BranchSide.Left ? along : -along) * road.WidthMm;

        return off <= Int128.Abs(along)
            ? null
            : Exact.Rounded((2 * (Int128)innerHalfWidthMm * road.HeadingLength * length) + tilt, 2 * off);
    }

    /// <summary>
    /// Gives each pair of such roads one border, their cuts being level. False when one of a pair ends before
    /// the other starts, bends within the border or goes past the junction where the other one ends.
    /// </summary>
    public static bool Join(BranchAxis[] ring, bool[] onTop, long[] cuts, int toleranceMm)
    {
        for (var i = 0; i < ring.Length; i++)
        {
            var j = (i + 1) % ring.Length;
            if (onTop[i] && !ShareBorder(ring[i], ring[j], (cuts[i], cuts[j]), toleranceMm))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Makes the roads of every run start level with the one whose cut is farthest.</summary>
    // As many passes as roads carry the farthest cut to the end of any run.
    public static void LevelCuts(BranchAxis[] ring, bool[] onTop, long[] cuts)
    {
        for (var pass = 0; pass < ring.Length; pass++)
        {
            for (var i = 0; i < ring.Length; i++)
            {
                if (onTop[i])
                {
                    var j = (i + 1) % ring.Length;
                    var ahead = AheadOf(ring[i], ring[j].Node);
                    cuts[i] = Math.Max(cuts[i], ahead + cuts[j]);
                    cuts[j] = cuts[i] - ahead;
                }
            }
        }
    }

    // The border runs up the middle of the shared band to where the shorter road ends, or to where the
    // junction at the far end of one takes it over, then steps over to the edge of the road that carries on at
    // its own width. Both strips take the very same points.
    private static bool ShareBorder(
        BranchAxis axis, BranchAxis next, (long Own, long Next) cuts, int toleranceMm)
    {
        var rounding = RoundingInTolerances * toleranceMm;
        var band = BandOf(axis, next, rounding);
        if (cuts.Own >= axis.Length || cuts.Next >= next.Length || band.End <= cuts.Own
            || !IsStraight(axis, next, band, rounding) || band.OnePassesTheFarJunction)
        {
            return false;
        }

        // Both taken over: the two junctions meet on the middle line and no road steps out.
        if (band.Taken.Own && band.Taken.Next)
        {
            Mm2[] start = [axis.Beside(cuts.Own, band.Middle)];
            axis.ShareBorder(BranchSide.Left, (cuts.Own, band.End), start, continues: false);
            next.ShareBorder(BranchSide.Right, (cuts.Next, band.End - band.Ahead), start, continues: false);

            return true;
        }

        StepOut(axis, next, cuts, band);

        return true;
    }

    // The border is drawn along the first line of both roads: neither may bend before it ends.
    private static bool IsStraight(BranchAxis axis, BranchAxis next, Band band, int rounding) =>
        band.End <= axis.StraightLength(rounding) && band.End - band.Ahead <= next.StraightLength(rounding);

    private static Band BandOf(BranchAxis axis, BranchAxis next, int rounding)
    {
        var ahead = AheadOf(axis, next.Node);
        var end = Math.Min(Math.Min(axis.Length, ahead + next.Length), Math.Min(axis.Limit, ahead + next.Limit));

        return new(
            ahead,
            end,
            ((2.0 * LeftOf(axis, next.Node)) + axis.WidthMm - next.WidthMm) / 4,
            (axis.ReachesFarCut(end, rounding), next.ReachesFarCut(end - ahead, rounding)),
            OwnOutlasts: axis.Length - ahead - next.Length > rounding,
            NextOutlasts: ahead + next.Length - axis.Length > rounding);
    }

    private static void StepOut(BranchAxis axis, BranchAxis next, (long Own, long Next) cuts, Band band)
    {
        // The road the far junction takes over goes on at its own width; with neither, the longer one does.
        var (ownCarriesOn, nextCarriesOn) = band.Taken.Own || band.Taken.Next
            ? band.Taken
            : (band.OwnOutlasts, band.NextOutlasts);
        Mm2[] step = ownCarriesOn ? [axis.PointAt(band.End, BranchSide.Left)]
            : nextCarriesOn ? [next.PointAt(band.End - band.Ahead, BranchSide.Right)]
            : [];
        Mm2[] border = [axis.Beside(cuts.Own, band.Middle), axis.Beside(band.End, band.Middle), .. step];

        axis.ShareBorder(BranchSide.Left, (cuts.Own, band.End), border, ownCarriesOn);
        next.ShareBorder(BranchSide.Right, (cuts.Next, band.End - band.Ahead), border, nextCarriesOn);
    }

    private static (long X, long Z) WayOf(BranchAxis axis) =>
        ((long)axis.Heading.X - axis.Node.X, (long)axis.Heading.Z - axis.Node.Z);

    // South is +Z, so the left of a way (x, z) is (z, -x).
    private static long LeftOf(BranchAxis axis, Mm2 point)
    {
        var (x, z) = WayOf(axis);

        return (long)Exact.Rounded(
            ((Int128)(point.X - (long)axis.Node.X) * z) - ((Int128)(point.Z - (long)axis.Node.Z) * x),
            axis.HeadingLength);
    }

    private static long AheadOf(BranchAxis axis, Mm2 point) =>
        (long)Exact.Rounded(Predicates.Dot(axis.Node, axis.Heading, point), axis.HeadingLength);

    // What two roads share, along the first of them: how far ahead of its node the other one starts, where the
    // border ends, how far to the left it runs and which of the two the junction at its other end takes over there.
    private readonly record struct Band(
        long Ahead, long End, double Middle, (bool Own, bool Next) Taken, bool OwnOutlasts, bool NextOutlasts)
    {
        // One road ends on another junction and the other one goes on through its platform without joining it.
        public bool OnePassesTheFarJunction =>
            Taken.Own != Taken.Next && (Taken.Own ? NextOutlasts : OwnOutlasts);
    }
}
