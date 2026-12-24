using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>Where the platform of a junction ends on one of its branches, from the node of that branch.</summary>
internal readonly record struct JunctionCut(long SegmentId, Mm2 Node, long CutMm);

/// <summary>The platform at one end of a piece of a plan section.</summary>
internal readonly record struct PlatformEnd(long CutMm, PlatformPlane Plane);

/// <summary>A piece of a plan section with a platform at one of its ends or at both.</summary>
/// <param name="Axis">A slice of the axis of its section.</param>
/// <param name="Stroke">The stroke of its section, which says where the axis is a line and where an arc.</param>
internal readonly record struct RampedPiece(ReadOnlyMemory<Mm2> Axis, PlatformEnd? From, PlatformEnd? To, Stroke Stroke);

/// <summary>What the ramps of a section are checked with.</summary>
/// <param name="RampMm">`junction_ramp_m`.</param>
/// <param name="MaxRisePpm">The steepest rise of the section, from `max_slope_deg` of its type, in millionths.</param>
/// <param name="WidthMm">The width of the section: its ramps are read on the axis and on both edges.</param>
internal readonly record struct RampLimits(int RampMm, int MaxRisePpm, int WidthMm);

/// <summary>A ramp beside a platform, from and to along the axis of its section.</summary>
/// <param name="PieceAxis">The axis of the piece it lies on, which starts at <paramref name="PieceFromMm"/>.</param>
internal readonly record struct Ramp(ReadOnlyMemory<Mm2> PieceAxis, long PieceFromMm, long FromMm, long ToMm);

/// <summary>
/// The ramps between the platforms of the junctions of a plan and the profiles of its sections (ADR-0016 D4):
/// up to where the platform ends the surface lies on its plane, and it takes `junction_ramp_m` to reach the
/// profile. Where two platforms leave less than that between them, the ramps share what there is.
/// </summary>
internal sealed class RoadPlanRamps(IReadOnlyList<PlanEdge> plan)
{
    // A level is a whole number of tenths of a millimetre, so two of them can differ by one more than the ramp
    // drawn between them (as in SlopeCheck).
    private const int RoundingUnits = 1;

    // A unit conversion: rises are given in millionths of the run.
    private const int PartsPerMillion = 1_000_000;

    // A unit conversion: the runs along a curve are kept finer than the grid of the plane.
    private const int UmPerMm = 1_000;

    private readonly SortedDictionary<int, RampedPiece> _pieces = [];

    /// <summary>Takes note of a platform on the pieces of the plan among its branches.</summary>
    public void Add(ImmutableArray<JunctionCut> cuts, PlatformPlane plane)
    {
        foreach (var cut in cuts)
        {
            // The pieces of the plan are the first provisional ids, in their order.
            var index = cut.SegmentId - CompoundJunction.ProvisionalId(0);
            if (index < 0 || index >= plan.Count)
            {
                continue;
            }

            var axis = plan[(int)index].Axis;
            var piece = _pieces.GetValueOrDefault((int)index, new(axis, null, null, plan[(int)index].Stroke));
            var end = new PlatformEnd(cut.CutMm, plane);
            _pieces[(int)index] = axis.Span[0] == cut.Node ? piece with { From = end } : piece with { To = end };
        }
    }

    public IReadOnlyList<RampedPiece> Of(int section) =>
        [.. _pieces.Where(piece => plan[piece.Key].Section == section).Select(piece => piece.Value)];

    /// <summary>The level of a point of a strip, given how far along the axis of its section it is.</summary>
    public static Func<Mm2, long, int> Over(
        ReadOnlyMemory<Mm2> sectionAxis, IReadOnlyList<RampedPiece> pieces, int rampMm, Func<long, int> profile)
    {
        var spans = pieces.Select(piece =>
        {
            var (from, to) = SpanOf(sectionAxis.Span, piece.Axis.Span);

            return (From: from, To: to, Piece: piece);
        }).ToArray();

        return (point, along) =>
        {
            var height = profile(along);
            foreach (var (from, to, piece) in spans)
            {
                if (along < from || along > to)
                {
                    continue;
                }

                var ramp = RampLength(from, to, piece, rampMm);
                height = Towards(height, piece.From, along - from, ramp, point);

                return Towards(height, piece.To, to - along, ramp, point);
            }

            return height;
        };
    }

    /// <summary>The ramps of a section steeper than its limit: from and to along its axis, in mm.</summary>
    public static IEnumerable<(long FromMm, long ToMm)> TooSteep(
        ReadOnlyMemory<Mm2> sectionAxis, IReadOnlyList<RampedPiece> pieces, RampLimits limits, Func<long, int> profile)
    {
        var level = Over(sectionAxis, pieces, limits.RampMm, profile);

        return pieces.SelectMany(piece => RampsOf(sectionAxis.Span, piece, limits.RampMm))
            .Where(ramp => IsSteeper(ramp, level, limits))
            .Select(ramp => (ramp.FromMm, ramp.ToMm))
            .ToList();
    }

    // The ramps of a piece, one beside each of its platforms, along the axis of its section.
    private static List<Ramp> RampsOf(ReadOnlySpan<Mm2> sectionAxis, RampedPiece piece, int rampMm)
    {
        var (from, to) = SpanOf(sectionAxis, piece.Axis.Span);
        var ramp = RampLength(from, to, piece, rampMm);
        if (ramp == 0)
        {
            return [];
        }

        var ramps = new List<Ramp>();
        if (piece.From is { } start)
        {
            ramps.Add(new(piece.Axis, from, from + start.CutMm, from + start.CutMm + ramp));
        }

        if (piece.To is { } end)
        {
            ramps.Add(new(piece.Axis, from, to - end.CutMm - ramp, to - end.CutMm));
        }

        return ramps;
    }

    // Two platforms closer than two ramps share what there is between them.
    private static long RampLength(long from, long to, RampedPiece piece, int rampMm) =>
        Math.Clamp(to - from - (piece.From?.CutMm ?? 0) - (piece.To?.CutMm ?? 0), 0, rampMm);

    // A platform tilted across leaves the edges of a ramp steeper than its axis (story 073), so all three are read.
    private static bool IsSteeper(Ramp ramp, Func<Mm2, long, int> level, RampLimits limits)
    {
        var lengths = TerrainFollowingProfile.LengthsOf(ramp.PieceAxis.Span);
        var turns = TurnsOf(ramp.PieceAxis.Span);
        var stations = SamplesOf(ramp).Select(at => (At: at, Station: StationAt(ramp, lengths, at))).ToList();

        return LinesOf(limits.WidthMm).Any(offsetMm =>
        {
            var shortenings = ShorteningsOf(lengths, turns, offsetMm);
            var samples = stations
                .Select(station => (
                    RunUm: (station.At * UmPerMm) - ShortenedUm(ramp, lengths, shortenings, station.At),
                    Height: level(station.Station.Beside(offsetMm), station.At)))
                .ToList();

            return samples.Zip(samples.Skip(1)).Any(pair =>
                (Int128)(Math.Abs((long)pair.Second.Height - pair.First.Height) - RoundingUnits)
                    * PartsPerMillion * UmPerMm
                > (Int128)limits.MaxRisePpm * (pair.Second.RunUm - pair.First.RunUm) * GroundSurface.TenthMmPerMm);
        });
    }

    // The tangent of half the turn at each vertex, positive towards the side of the positive offsets. An end of the
    // axis turns as its neighbour does: its chord may be one of an arc that goes on past it.
    private static double[] TurnsOf(ReadOnlySpan<Mm2> axis)
    {
        var turns = new double[axis.Length];
        for (var i = 1; i < axis.Length - 1; i++)
        {
            var (ax, az) = ((long)axis[i].X - axis[i - 1].X, (long)axis[i].Z - axis[i - 1].Z);
            var (bx, bz) = ((long)axis[i + 1].X - axis[i].X, (long)axis[i + 1].Z - axis[i].Z);
            var denominator = (DetMath.Sqrt((ax * ax) + (az * az)) * DetMath.Sqrt((bx * bx) + (bz * bz)))
                + (ax * bx) + (az * bz);
            turns[i] = denominator > 0 ? ((ax * bz) - (az * bx)) / denominator : 0;
        }

        if (axis.Length > 2)
        {
            (turns[0], turns[^1]) = (turns[1], turns[^2]);
        }

        return turns;
    }

    // How much shorter than each chord the line beside it is, on the inside of a curve. The outside is read with
    // the run of the axis, which is never longer than its own. A line cannot shorten by more than its chord, which
    // it would where the axis all but turns back on itself.
    private static long[] ShorteningsOf(long[] lengths, double[] turns, int offsetMm) =>
        [.. lengths.Select((length, i) => i == 0
            ? 0L
            : (long)Math.Clamp(
                offsetMm * (turns[i - 1] + turns[i]) * UmPerMm, 0d, (double)(length - lengths[i - 1]) * UmPerMm))];

    // How much shorter than the axis the line beside it is from the start of the piece to a distance along.
    private static long ShortenedUm(Ramp ramp, long[] lengths, long[] shortenings, long alongSectionMm)
    {
        var distance = alongSectionMm - ramp.PieceFromMm;
        long total = 0;
        for (var chord = 1; chord < lengths.Length && lengths[chord - 1] < distance; chord++)
        {
            var run = lengths[chord] - lengths[chord - 1];
            var covered = Math.Min(distance - lengths[chord - 1], run);
            total += run == 0 ? 0 : (long)Exact.Rounded((Int128)shortenings[chord] * covered, run);
        }

        return total;
    }

    // The axis and the two edges of a section, as how far beside the axis they lie.
    private static int[] LinesOf(int widthMm) => widthMm / 2 == 0 ? [0] : [0, widthMm / 2, -(widthMm / 2)];

    // The levels are laid cell by cell, so the ramp is read at that step and at its two ends.
    private static IEnumerable<long> SamplesOf(Ramp ramp)
    {
        for (var at = ramp.FromMm; at < ramp.ToMm; at += GridResolve.CellSizeMm)
        {
            yield return at;
        }

        yield return ramp.ToMm;
    }

    // The point of the axis of the piece of a ramp at a distance along its section, and the chord it lies on.
    private static AxisStation StationAt(Ramp ramp, long[] lengths, long alongSectionMm)
    {
        var axis = ramp.PieceAxis.Span;
        var distance = alongSectionMm - ramp.PieceFromMm;
        var chord = 1;
        while (chord < axis.Length - 1 && lengths[chord] < distance)
        {
            chord++;
        }

        var (from, to) = (axis[chord - 1], axis[chord]);
        var run = lengths[chord] - lengths[chord - 1];
        if (run == 0)
        {
            return new(from, from, to, run);
        }

        var along = Math.Clamp(distance - lengths[chord - 1], 0, run);
        var point = new Mm2(
            (int)(from.X + Exact.Rounded((Int128)((long)to.X - from.X) * along, run)),
            (int)(from.Z + Exact.Rounded((Int128)((long)to.Z - from.Z) * along, run)));

        return new(point, from, to, run);
    }

    // A point of an axis on the chord from one vertex to the next, whose length is the run.
    private readonly record struct AxisStation(Mm2 Point, Mm2 From, Mm2 To, long Run)
    {
        // The point square to the chord at that distance; a chord of no length has no side.
        public Mm2 Beside(int offsetMm) => Run == 0 || offsetMm == 0
            ? Point
            : new(
                (int)(Point.X - Exact.Rounded((Int128)((long)To.Z - From.Z) * offsetMm, Run)),
                (int)(Point.Z + Exact.Rounded((Int128)((long)To.X - From.X) * offsetMm, Run)));
    }

    // A piece is a slice of the axis of its section: where it lies in it is how far along it starts and ends, also
    // where the axis passed by one of its ends before (CA-H061-1).
    private static (long From, long To) SpanOf(ReadOnlySpan<Mm2> sectionAxis, ReadOnlySpan<Mm2> piece)
    {
        if (!sectionAxis.Overlaps(piece, out var first))
        {
            throw new ArgumentException("A ramped piece is not a slice of the axis of its section.", nameof(piece));
        }

        return (AxisWalk.LengthOf(sectionAxis[..(first + 1)]), AxisWalk.LengthOf(sectionAxis[..(first + piece.Length)]));
    }

    // The height at a distance from the node of a platform, coming from the given one.
    private static int Towards(int height, PlatformEnd? end, long away, long ramp, Mm2 point)
    {
        if (end is not { } platform || away >= platform.CutMm + ramp)
        {
            return height;
        }

        var onPlane = platform.Plane.HeightAt(point);

        return away <= platform.CutMm
            ? onPlane
            : Exact.ToGrid(onPlane + Exact.Rounded((Int128)((long)height - onPlane) * (away - platform.CutMm), ramp));
    }
}
