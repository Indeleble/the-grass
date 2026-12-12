using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Geometry;

/// <summary>A stretch of road that may hold the closest point: its identifier and its sampled axis.</summary>
/// <param name="Polyline">
/// The whole axis of the stretch, from its first vertex, never a piece of it: the length along is measured
/// from the first vertex given, so the pillars would get a wrong one from a piece.
/// </param>
public readonly record struct AxisCandidate(long SegmentId, ReadOnlyMemory<Mm2> Polyline);

/// <summary>A point on the axis of a stretch, as seen from the point that was asked about.</summary>
/// <param name="LengthAlongMm">Accumulated length of the axis from its first vertex to the position.</param>
/// <param name="SquaredDistanceMm2">From the asked point to the position, in square millimetres.</param>
public readonly record struct AxisPoint(long SegmentId, Mm2 Position, int LengthAlongMm, long SquaredDistanceMm2);

/// <summary>Queries over sampled axes, shared by the snapping and the pillars (ADR-0016 D10).</summary>
public static class AxisQueries
{
    /// <summary>
    /// The point of the candidate axes closest to the asked one, or null when none is within the maximum
    /// distance, itself included. Between equally close points the lower segment identifier wins and then the
    /// shorter length along, whatever the order of the candidates.
    /// </summary>
    /// <remarks>
    /// The foot on each chord is rounded to the millimetre first, and everything is decided from that integer
    /// point (ADR-0016 D2).
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The maximum distance is negative.</exception>
    /// <exception cref="ArgumentException">An axis has fewer than two vertices.</exception>
    public static AxisPoint? ClosestPointOnAxis(
        Mm2 point, ReadOnlySpan<AxisCandidate> candidates, int maxDistanceMm)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxDistanceMm);
        var maxSquared = (long)maxDistanceMm * maxDistanceMm;
        AxisPoint? best = null;

        foreach (var candidate in candidates)
        {
            var polyline = candidate.Polyline.Span;
            if (polyline.Length < 2)
            {
                throw new ArgumentException("A polyline has at least two vertices.", nameof(candidates));
            }

            var found = ClosestOn(candidate.SegmentId, polyline, point);
            if (found.SquaredDistanceMm2 <= maxSquared && (best is null || IsBetter(found, best.Value)))
            {
                best = found;
            }
        }

        return best;
    }

    private static bool IsBetter(AxisPoint found, AxisPoint best) =>
        (found.SquaredDistanceMm2, found.SegmentId, found.LengthAlongMm)
            .CompareTo((best.SquaredDistanceMm2, best.SegmentId, best.LengthAlongMm)) < 0;

    private static AxisPoint ClosestOn(long segmentId, ReadOnlySpan<Mm2> polyline, Mm2 point)
    {
        var position = polyline[0];
        var squared = long.MaxValue;
        double along = 0;
        double travelled = 0;

        for (var i = 1; i < polyline.Length; i++)
        {
            var foot = Foot.Of(polyline[i - 1], polyline[i], point);
            var footSquared = Predicates.Dot(point, foot.Position, foot.Position);

            // Only a strictly closer chord replaces the earlier one, which is the shorter way along.
            if (footSquared < squared)
            {
                position = foot.Position;
                squared = footSquared;
                along = travelled + foot.FromStart;
            }

            travelled += foot.ChordLength;
        }

        return new(segmentId, position, GeoRound.ToInt32(along), squared);
    }

    // The point of a chord closest to another one, with its distance from the start of the chord.
    private readonly record struct Foot(Mm2 Position, double FromStart, double ChordLength)
    {
        public static Foot Of(Mm2 start, Mm2 end, Mm2 point)
        {
            var lengthSquared = Predicates.Dot(start, end, end);
            var projection = Predicates.Dot(start, end, point);
            var length = DetMath.Sqrt(lengthSquared);

            // Which side of each end the foot falls is decided in integers, and covers a chord of no length.
            if (projection <= 0)
            {
                return new(start, 0, length);
            }

            if (projection >= lengthSquared)
            {
                return new(end, length, length);
            }

            var x = Coordinate(start.X, end.X, projection, lengthSquared);
            var z = Coordinate(start.Z, end.Z, projection, lengthSquared);

            return new(new(x, z), projection / length, length);
        }

        // In integers, rounded once: the product passes what a double holds exactly on chords of some 200 m.
        private static int Coordinate(int start, int end, long projection, long lengthSquared)
        {
            var dividend = ((Int128)start * lengthSquared) + ((Int128)((long)end - start) * projection);

            return Exact.ToGrid(Exact.Rounded(dividend, lengthSquared));
        }
    }
}
