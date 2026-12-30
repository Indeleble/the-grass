using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>Where the platform of a junction ends on one of its branches, from the node of that branch.</summary>
internal readonly record struct JunctionCut(long SegmentId, Mm2 Node, long CutMm);

/// <summary>The platform at one end of a piece of a plan section.</summary>
internal readonly record struct PlatformEnd(long CutMm, PlatformPlane Plane)
{
    /// <summary>The longest its ramp can be: what there is up to the ramp of a deck.</summary>
    public long RoomMm { get; init; } = long.MaxValue;
}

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
internal readonly record struct Ramp(
    ReadOnlyMemory<Mm2> PieceAxis, Stroke Stroke, long PieceFromMm, long FromMm, long ToMm);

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

    /// <summary>
    /// The pieces with the ramps of their platforms kept off those of the decks, which are already at the limit: they
    /// start at the foot. A deck ramp that does not end before the platform leaves its ramp as it was.
    /// </summary>
    public static IReadOnlyList<RampedPiece> ClearOf(
        ReadOnlyMemory<Mm2> sectionAxis, IReadOnlyList<RampedPiece> pieces, IReadOnlyList<DeckRamp> decks)
    {
        if (decks.Count == 0)
        {
            return pieces;
        }

        return
        [
            .. pieces.Select(piece =>
            {
                var (from, to) = SpanOf(sectionAxis.Span, piece.Axis.Span);
                var ahead = from + (piece.From?.CutMm ?? 0);
                var behind = to - (piece.To?.CutMm ?? 0);

                return piece with
                {
                    From = piece.From is { } start
                        ? start with { RoomMm = RoomOf(decks.Select(deck => deck.FromMm - ahead)) }
                        : null,
                    To = piece.To is { } end
                        ? end with { RoomMm = RoomOf(decks.Select(deck => behind - deck.ToMm)) }
                        : null,
                };
            }),
        ];
    }

    // A foot right at the platform leaves a millimetre, so that the step between them is still checked.
    private static long RoomOf(IEnumerable<long> rooms) =>
        rooms.Where(room => room >= 0).Select(room => Math.Max(1, room)).DefaultIfEmpty(long.MaxValue).Min();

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

    /// <summary>
    /// The ends of decks a platform reaches at another height, on the axis or on an edge, which leaves no room for a
    /// ramp: from and to along the axis, in mm. Within the rise of one sample at the limit the deck already touches
    /// the ground, as for its ramp.
    /// </summary>
    public static IEnumerable<(long FromMm, long ToMm)> StepsOffDecks(
        ReadOnlyMemory<Mm2> sectionAxis, IReadOnlyList<RampedPiece> pieces, RampLimits limits, SectionHeights profile,
        int sampleMm)
    {
        var level = Over(sectionAxis, pieces, limits.RampMm, profile.HeightAt);
        var reach = (long)limits.MaxRisePpm * sampleMm * GroundSurface.TenthMmPerMm / PartsPerMillion;

        return pieces.SelectMany(piece => EndsWithin(sectionAxis.Span, piece, profile.DeckEnds))
            .Where(end => StepAt(end, level, limits.WidthMm, profile.HeightAt(end.FromMm)) > reach + RoundingUnits)
            .Select(end => (end.FromMm, end.ToMm))
            .ToList();
    }

    // The ends of decks on a piece, as ramps of no length.
    private static List<Ramp> EndsWithin(ReadOnlySpan<Mm2> sectionAxis, RampedPiece piece, IReadOnlyList<long> deckEnds)
    {
        var (from, to) = SpanOf(sectionAxis, piece.Axis.Span);

        return [.. deckEnds.Where(at => at >= from && at <= to)
            .Select(at => new Ramp(piece.Axis, piece.Stroke, from, at, at))];
    }

    // The highest step off a deck. It is level across and a platform may be tilted, so the axis and both edges are
    // read, as in a ramp.
    private static long StepAt(Ramp end, Func<Mm2, long, int> level, int widthMm, int deck)
    {
        var edges = new RampEdges(end.PieceAxis.Span, end.Stroke);
        var station = StationAt(end, TerrainFollowingProfile.LengthsOf(end.PieceAxis.Span), end.FromMm);

        return LinesOf(widthMm).Max(offsetMm =>
            Math.Abs((long)level(PointBeside(edges, station, offsetMm), end.FromMm) - deck));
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
            var foot = from + start.CutMm + Math.Min(ramp, start.RoomMm);
            ramps.Add(new(piece.Axis, piece.Stroke, from, from + start.CutMm, foot));
        }

        if (piece.To is { } end)
        {
            var foot = to - end.CutMm - Math.Min(ramp, end.RoomMm);
            ramps.Add(new(piece.Axis, piece.Stroke, from, foot, to - end.CutMm));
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
        var edges = new RampEdges(ramp.PieceAxis.Span, ramp.Stroke);
        var stations = SamplesOf(ramp).Select(at => (At: at, Station: StationAt(ramp, lengths, at))).ToList();

        return LinesOf(limits.WidthMm).Any(offsetMm =>
        {
            var shortenings = ShorteningsOf(lengths, edges, offsetMm);
            var samples = stations
                .Select(station => (
                    RunUm: (station.At * UmPerMm) - ShortenedUm(ramp, lengths, shortenings, station.At),
                    Height: level(PointBeside(edges, station.Station, offsetMm), station.At)))
                .ToList();

            return samples.Zip(samples.Skip(1)).Any(pair =>
                (Int128)(Math.Abs((long)pair.Second.Height - pair.First.Height) - RoundingUnits)
                    * PartsPerMillion * UmPerMm
                > (Int128)limits.MaxRisePpm * (pair.Second.RunUm - pair.First.RunUm) * GroundSurface.TenthMmPerMm);
        });
    }

    private static Mm2 PointBeside(RampEdges edges, AxisStation station, int offsetMm) =>
        offsetMm == 0 || station.Run == 0
            ? station.Point
            : edges.Beside(station.Point, station.Chord, station.Fraction, offsetMm);

    // How much shorter than each chord the line beside it is, on the inside of a curve. The outside is read with
    // the run of the axis, which is never longer than its own. A line cannot shorten by more than its chord, which
    // it would where the axis all but turns back on itself.
    private static long[] ShorteningsOf(long[] lengths, RampEdges edges, int offsetMm) =>
        [.. lengths.Select((length, i) => i == 0
            ? 0L
            : (long)Math.Clamp(
                edges.ShorteningOf(i - 1, offsetMm) * UmPerMm, 0d, (double)(length - lengths[i - 1]) * UmPerMm))];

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
            return new(from, chord - 1, 0, run);
        }

        var along = Math.Clamp(distance - lengths[chord - 1], 0, run);
        var point = new Mm2(
            (int)(from.X + Exact.Rounded((Int128)((long)to.X - from.X) * along, run)),
            (int)(from.Z + Exact.Rounded((Int128)((long)to.Z - from.Z) * along, run)));

        return new(point, chord - 1, (double)along / run, run);
    }

    // A point of an axis on one of its chords, at a fraction of it; a chord of no run has no side.
    private readonly record struct AxisStation(Mm2 Point, int Chord, double Fraction, long Run);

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
    private static int Towards(int height, PlatformEnd? end, long away, long sharedRamp, Mm2 point)
    {
        if (end is not { } platform)
        {
            return height;
        }

        var ramp = Math.Min(sharedRamp, platform.RoomMm);
        if (away >= platform.CutMm + ramp)
        {
            return height;
        }

        var onPlane = platform.Plane.HeightAt(point);

        return away <= platform.CutMm
            ? onPlane
            : Exact.ToGrid(onPlane + Exact.Rounded((Int128)((long)height - onPlane) * (away - platform.CutMm), ramp));
    }
}
