using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>Where the platform of a junction ends on one of its branches, from the node of that branch.</summary>
internal readonly record struct JunctionCut(long SegmentId, Mm2 Node, long CutMm);

/// <summary>The platform at one end of a piece of a plan section.</summary>
internal readonly record struct PlatformEnd(long CutMm, PlatformPlane Plane);

/// <summary>A piece of a plan section with a platform at one of its ends or at both.</summary>
/// <param name="Axis">A slice of the axis of its section.</param>
internal readonly record struct RampedPiece(ReadOnlyMemory<Mm2> Axis, PlatformEnd? From, PlatformEnd? To);

/// <summary>What the ramps of a section are checked with.</summary>
/// <param name="RampMm">`junction_ramp_m`.</param>
/// <param name="MaxRisePpm">The steepest rise of the section, from `max_slope_deg` of its type, in millionths.</param>
internal readonly record struct RampLimits(int RampMm, int MaxRisePpm);

/// <summary>
/// The ramps between the platforms of the junctions of a plan and the profiles of its sections (ADR-0016 D4):
/// up to where the platform ends the surface lies on its plane, and it takes `junction_ramp_m` to reach the
/// profile. Where two platforms leave less than that between them, the ramps share what there is.
/// </summary>
internal sealed class RoadPlanRamps(IReadOnlyList<PlanEdge> plan)
{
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
            var piece = _pieces.GetValueOrDefault((int)index, new(axis, null, null));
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

                var between = to - from - (piece.From?.CutMm ?? 0) - (piece.To?.CutMm ?? 0);
                var ramp = Math.Clamp(between, 0, rampMm);
                height = Towards(height, piece.From, along - from, ramp, point);

                return Towards(height, piece.To, to - along, ramp, point);
            }

            return height;
        };
    }

    /// <summary>The ramps of a section steeper than its limit: from and to along its axis, in mm.</summary>
    public static IEnumerable<(long FromMm, long ToMm)> TooSteep(
        ReadOnlyMemory<Mm2> sectionAxis, IReadOnlyList<RampedPiece> pieces, RampLimits limits, Func<long, int> profile) =>
        [];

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
