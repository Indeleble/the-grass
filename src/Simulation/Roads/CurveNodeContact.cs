using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>An end of an axis of a piece, or none.</summary>
internal enum AxisEnd
{
    None,
    First,
    Last,
}

/// <summary>The end vertex of each of two pieces whose contacts are let off (story 079b).</summary>
internal readonly record struct CurveNodeExemption(AxisEnd Piece, AxisEnd Other);

/// <summary>
/// Whether the bands of two pieces touch, leaving out the contacts at a node of a curve just past a crossing both reach
/// (story herramientas-de-trazado 079b, rule 11). What is left out lies inside the band of the piece before the node,
/// which shares the crossing.
/// </summary>
internal static class CurveNodeContact
{
    /// <summary>
    /// Two axes that do not cross are closest at a vertex of one of them: they touch when one is within the half sum of
    /// the widths of the other, frontier included, but for the end vertex let off of each and for the vertices whose
    /// closest point on the other is the end vertex let off of the other.
    /// </summary>
    public static bool Touch(ReadOnlyMemory<Mm2> piece, ReadOnlyMemory<Mm2> other, long widthSum, CurveNodeExemption exemption)
    {
        var limit = widthSum * widthSum;

        return Reaches(piece, other, limit, exemption.Piece, exemption.Other)
            || Reaches(other, piece, limit, exemption.Other, exemption.Piece);
    }

    // Whether a vertex of one axis comes within the limit of the other.
    private static bool Reaches(ReadOnlyMemory<Mm2> from, ReadOnlyMemory<Mm2> to, long limit, AxisEnd fromEnd, AxisEnd toEnd)
    {
        var skipped = IndexOf(fromEnd, from.Length);
        var exempted = IndexOf(toEnd, to.Length) is var end and >= 0 ? to.Span[end] : (Mm2?)null;
        for (var i = 0; i < from.Length; i++)
        {
            if (i == skipped)
            {
                continue;
            }

            var closest = RoadPlanTopology.ClosestOn(to, from.Span[i]);
            if (closest.Position != exempted && 4 * closest.SquaredDistanceMm2 <= limit)
            {
                return true;
            }
        }

        return false;
    }

    private static int IndexOf(AxisEnd end, int length) => end switch
    {
        AxisEnd.First => 0,
        AxisEnd.Last => length - 1,
        _ => -1,
    };
}

/// <summary>
/// The ends of the pieces of a plan that are a node of a curve joined to the piece before or after it in the plan, and
/// the far stop of that piece: the crossing the node is just past (story 079b, conditions 1 and 2).
/// </summary>
internal sealed class CurveNodeEnds
{
    private readonly Func<(int Section, int Stop), RoadStop> _stopOf;

    // Looked up, never iterated.
    private readonly Dictionary<(int Section, int Stop), (AxisEnd End, RoadStop Far)[]> _ends = [];

    public CurveNodeEnds(
        IReadOnlyList<(int Section, int Stop)> pieces,
        Func<(int Section, int Stop), RoadStop> stopOf,
        Func<(int Section, int Stop), (int Section, int Stop), bool> isJoinedByACurveNode)
    {
        _stopOf = stopOf;
        for (var k = 0; k < pieces.Count; k++)
        {
            var ends = new List<(AxisEnd, RoadStop)>();
            if (k > 0 && isJoinedByACurveNode(pieces[k - 1], pieces[k]))
            {
                ends.Add((AxisEnd.First, stopOf(pieces[k - 1])));
            }

            if (k + 1 < pieces.Count && isJoinedByACurveNode(pieces[k], pieces[k + 1]))
            {
                ends.Add((AxisEnd.Last, stopOf(pieces[k + 1] with { Stop = pieces[k + 1].Stop + 1 })));
            }

            _ends[pieces[k]] = [.. ends];
        }
    }

    /// <summary>
    /// Between two pieces of the plan: the node of a curve of one whose piece before reaches an end of the other, or
    /// the nodes of both when their pieces before reach the same crossing; none otherwise.
    /// </summary>
    public CurveNodeExemption Between((int Section, int Stop) piece, (int Section, int Stop) other)
    {
        var (pieceEnds, otherEnds) = (EndsOf(piece), EndsOf(other));
        var (ofPiece, ofOther) = (_ends[piece], _ends[other]);
        if (ofPiece.FirstOrDefault(end => otherEnds.Contains(Normal(end.Far))) is { End: not AxisEnd.None } reaching)
        {
            return new(reaching.End, AxisEnd.None);
        }

        if (ofOther.FirstOrDefault(end => pieceEnds.Contains(Normal(end.Far))) is { End: not AxisEnd.None } reached)
        {
            return new(AxisEnd.None, reached.End);
        }

        return ofPiece.SelectMany(first => ofOther.Where(second => Normal(first.Far) == Normal(second.Far))
                .Select(second => new CurveNodeExemption(first.End, second.End)))
            .FirstOrDefault();
    }

    /// <summary>Against a road of the network: the node of a curve of the piece whose piece before reaches the road.</summary>
    public AxisEnd Beside((int Section, int Stop) piece, Func<RoadStop, bool> reaches) =>
        _ends[piece].FirstOrDefault(end => reaches(end.Far)).End;

    private RoadStop[] EndsOf((int Section, int Stop) piece) =>
        [Normal(_stopOf(piece)), Normal(_stopOf(piece with { Stop = piece.Stop + 1 }))];

    private static RoadStop Normal(RoadStop stop) => RoadPlanJunctions.Normal(stop);
}
