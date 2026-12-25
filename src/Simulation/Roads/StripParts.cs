using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

// A bend of the stroke of a road, not drawn when its junction cannot be built, with its number along the road.
internal readonly record struct Bend(JunctionPieces? Drawn, int Ordinal);

/// <summary>
/// The parts the axis of a road is cut into, a strip each: at the bends of its stroke and, with no bend there, where
/// one strip cannot be drawn simple.
/// </summary>
internal sealed class StripParts
{
    // Technical values: the two branches of a bend, towards the start of its road and towards its end.
    public const long BehindABend = 0;
    public const long AheadOfABend = 1;

    private readonly Mm2[] _axis;
    private readonly int _widthMm;
    private readonly (StripEnd? Start, StripEnd? End) _ends;

    // The vertices of the axis where its strip is cut, with the bend drawn at each one.
    private readonly List<int> _at;
    private readonly List<Bend?> _bends;

    // The ring of each part, once looked at: the check of a long ring is quadratic, so it is made only once.
    private readonly List<PartRing?> _rings;

    /// <param name="ends">Where the whole strip is cut at the start and at the end of the road.</param>
    public StripParts(
        Mm2[] axis, int widthMm, (StripEnd? Start, StripEnd? End) ends, IReadOnlyList<(int Vertex, Bend Bend)> bends)
    {
        _axis = axis;
        _widthMm = widthMm;
        _ends = ends;
        _at = [.. bends.Select(bend => bend.Vertex)];
        _bends = [.. bends.Select(bend => (Bend?)bend.Bend)];
        _rings = [.. new PartRing?[_at.Count + 1]];
    }

    /// <summary>Whether the road has no cut between its ends.</summary>
    public bool IsWhole => _at.Count == 0;

    /// <summary>The bend at each cut, or null.</summary>
    public IReadOnlyList<Bend?> Bends => _bends;

    // A ring comes back to where it starts: as one strip square at both ends, on one node or on two close together,
    // it would cross itself there. It is cut square in two at its middle vertex, with no bend between the halves.
    public void CutRingInTwo()
    {
        if (IsWhole && _axis.Length > 2)
        {
            Cut(0, MiddleOf(_axis));
        }
    }

    // [PREGUNTA: aplicada la recomendada] A part whose axis comes back within its width of itself would have a
    // ring that is not simple: it is cut square between the two places, with no bend there, until no part does.
    // The parts overlap, which is accepted: the evaluator rejects the plan with self_overlap (CA-H065a-1).
    public void CutWhereItPassesBesideItself()
    {
        var part = 0;
        while (part <= _at.Count)
        {
            var (from, to) = RunOf(part);
            if (AxisSelfOverlap.CutVertex(_axis.AsSpan(from, to - from + 1), _widthMm) is { } cut)
            {
                // The first of the two halves is looked at again.
                Cut(part, from + cut);
                continue;
            }

            part++;
        }
    }

    // Two cuts that do not fit in a part would turn its strip inside out: the bends at both ends of such a part are
    // not drawn, and the strips are cut square there (CA-H068-1). Every part is looked at before any bend is
    // dropped, so that the result does not hang on the way the road is walked. A part that is not simple even
    // square at both ends (an arc tighter than half the width) is no fault of its bends, which are kept.
    public void DropBendsThatDoNotFit()
    {
        var misfits = Enumerable.Range(0, _at.Count + 1)
            .Where(part => SimpleRingOf(part) is null && IsSimpleSquare(part))
            .ToList();
        foreach (var cut in misfits.SelectMany(part => new[] { part - 1, part }).Where(cut => cut >= 0 && cut < _bends.Count))
        {
            if (_bends[cut] is not null)
            {
                _bends[cut] = null;
                (_rings[cut], _rings[cut + 1]) = (null, null);
            }
        }
    }

    // A part whose ring is still not simple with its bends gone (the cut of a node, a turn of a few millimetres) is
    // cut square at its middle vertex, with no bend there. A single chord is drawn square: always a rectangle.
    // A part its two cuts just fill has no strip, and gives no ring.
    public IEnumerable<List<Mm2>> Rings()
    {
        var part = 0;
        while (part <= _at.Count)
        {
            var (from, to) = RunOf(part);
            var ring = SimpleRingOf(part);
            if (ring is null && to - from > 1)
            {
                // The first of the two halves is looked at again.
                Cut(part, from + MiddleOf(_axis.AsSpan(from, to - from + 1)));
                continue;
            }

            if (ring is not { Count: 0 })
            {
                yield return ring ?? StripRings.Square(_axis.AsSpan(from, to - from + 1), _widthMm);
            }

            part++;
        }
    }

    // Of two middle vertices the lower one by (z, x), so that the cut does not hang on the way the road is walked.
    private static int MiddleOf(ReadOnlySpan<Mm2> axis)
    {
        var (low, high) = ((axis.Length - 1) / 2, axis.Length / 2);

        return (axis[low].Z, axis[low].X).CompareTo((axis[high].Z, axis[high].X)) <= 0 ? low : high;
    }

    // A square cut inside a part, which leaves it in two.
    private void Cut(int part, int vertex)
    {
        _at.Insert(part, vertex);
        _bends.Insert(part, null);
        _rings[part] = null;
        _rings.Insert(part, null);
    }

    private (int From, int To) RunOf(int part) =>
        (part == 0 ? 0 : _at[part - 1], part < _at.Count ? _at[part] : _axis.Length - 1);

    private bool IsSimpleSquare(int part)
    {
        var (from, to) = RunOf(part);

        return StripRings.Simple(_axis.AsSpan(from, to - from + 1), _widthMm, null, null) is not null;
    }

    private List<Mm2>? SimpleRingOf(int part) => (_rings[part] ??= new(Look(part))).Ring;

    private List<Mm2>? Look(int part)
    {
        var (from, to) = RunOf(part);
        var start = part == 0 ? _ends.Start : StripEnd.Of(BranchOf(_bends[part - 1]?.Drawn, AheadOfABend));
        var end = part == _at.Count ? _ends.End : StripEnd.Of(BranchOf(_bends[part]?.Drawn, BehindABend));

        return StripRings.Simple(_axis.AsSpan(from, to - from + 1), _widthMm, start, end);
    }

    private static BranchCut? BranchOf(JunctionPieces? bend, long segmentId)
    {
        foreach (var branch in bend is null ? [] : bend.Branches)
        {
            if (branch.Axis.SegmentId == segmentId)
            {
                return branch;
            }
        }

        return null;
    }

    // What was seen of a part: its simple ring, empty if there is no strip, or null if it has none.
    private readonly record struct PartRing(List<Mm2>? Ring);
}
