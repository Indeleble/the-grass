using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// Which pieces of a resolved plan go along a road of the network, and so are that road and cost nothing (rule 11,
/// «Uniones especiales»). Pure.
/// </summary>
internal sealed class RoadReuse
{
    private readonly RoadPlanGraph _graph;
    private readonly IRoadRulesReader _rules;
    private readonly long _spacingSquared;

    /// <param name="graph">The plan, with its topology already resolved: only that and its pieces are read.</param>
    public RoadReuse(RoadPlanGraph graph, IRoadRulesReader rules)
    {
        _graph = graph;
        _rules = rules;
        _spacingSquared = (long)rules.MinNodeSpacingMm * rules.MinNodeSpacingMm;
    }

    /// <summary>
    /// The road a piece is, if any. Along an existing road, with every point closer to its axis than the spacing, the
    /// piece is that road, unless it is a branch that leaves it.
    /// </summary>
    public RoadSectionId? Of(int section, int stop)
    {
        var piece = _graph.Piece(section, stop);
        if (piece.Length < 2)
        {
            return null;
        }

        var points = Probes(piece);
        var reused = _graph.NearPiece(section, piece).FirstOrDefault(near => points.All(point =>
            RoadPlanTopology.ClosestOn(near.Axis, point).SquaredDistanceMm2 < _spacingSquared)
            && !IsABranchOf(near, section, stop));

        return reused.Axis.IsEmpty ? null : reused.Section.Id;
    }

    // [PREGUNTA: aplicada la recomendada] A piece that leaves a junction with that road by an angle a junction allows
    // is not along it, however close to it its other end stays (story 079b-5). With both ends on the road it is.
    private bool IsABranchOf(NearSection near, int section, int stop)
    {
        var (start, end) = (_graph.Topology[section].Stops[stop], _graph.Topology[section].Stops[stop + 1]);
        var startsOnIt = RoadPlanChecks.Shares(start, near.Section);
        if (startsOnIt == RoadPlanChecks.Shares(end, near.Section))
        {
            return false;
        }

        var node = startsOnIt ? start : end;
        var axis = _graph.Piece(section, stop).ToArray();
        if (!startsOnIt)
        {
            Array.Reverse(axis);
        }

        var planned = _graph.Plan.Sections[section];
        var leaving = AxisBranch.Of(0, axis, planned.WidthMm, AxisBranch.StopsOf(planned.Stroke));
        var stopsOfTheRoad = AxisBranch.StopsOf(near.Section.Stroke);

        return WaysAlong(near, node)
            .Select(way => AxisBranch.Of(1, way, near.Section.WidthMm, stopsOfTheRoad))
            .All(way => _rules.JunctionLimits.CheckAngles(node.Position, [leaving, way]) is null);
    }

    // The axis of a road from a node on it: one way from each of its ends, both from its middle.
    private static IEnumerable<Mm2[]> WaysAlong(NearSection near, RoadStop node)
    {
        var axis = near.Axis.ToArray();
        if (node.Kind == RoadStopKind.OnSection)
        {
            var along = AxisWalk.AlongOf(near.Axis, node.Position);
            yield return AxisWalk.Between(axis, node.Position, along, axis[^1], long.MaxValue);
            yield return [.. AxisWalk.Between(axis, axis[0], 0, node.Position, along).Reverse()];
            yield break;
        }

        if (node.EntityId == near.Section.Start.Value)
        {
            yield return axis;
        }

        if (node.EntityId == near.Section.End.Value)
        {
            yield return [.. axis.Reverse()];
        }
    }

    private static List<Mm2> Probes(ReadOnlyMemory<Mm2> piece)
    {
        var vertices = piece.Span;
        var probes = new List<Mm2> { vertices[0] };
        for (var i = 1; i < vertices.Length; i++)
        {
            var (from, to) = (vertices[i - 1], vertices[i]);
            probes.Add(Middle(from, to));
            probes.Add(to);
        }

        return probes;
    }

    private static Mm2 Middle(Mm2 from, Mm2 to) =>
        new((int)(((long)from.X + to.X) / 2), (int)(((long)from.Z + to.Z) / 2));
}
