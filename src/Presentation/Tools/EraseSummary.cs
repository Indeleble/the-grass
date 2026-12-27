using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>What the panel and the dialog say of the marks (drawing tools, rules 6 and 15).</summary>
/// <param name="Sections">A road being replaced and its works are one.</param>
/// <param name="LengthM">That of the roads, not of the works that replace them.</param>
/// <param name="Junctions">Nodes of three branches or more that are left with fewer than three.</param>
public sealed record EraseSummary(int Sections, double LengthM, int Junctions)
{
    private const int BranchesOfAJunction = 3;
    private const double MillimetresPerMetre = 1000;

    /// <param name="marked">The sections marked, the same that are sent, all of them live in the network.</param>
    /// <param name="queued">The sections of the orders in the queue, which are already as good as gone.</param>
    public static EraseSummary Of(PublishedRoadNetwork network, IReadOnlyList<long> marked, IReadOnlyList<long> queued)
    {
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(marked);
        ArgumentNullException.ThrowIfNull(queued);
        var sections = marked.Select(network.Section).ToList();

        // [PREGUNTA: aplicada la recomendada] The works that replace a marked road are not a section of their own.
        var works = sections.Select(section => section.ReplacedBy).OfType<long>().ToHashSet();
        var roads = sections.Where(section => !works.Contains(section.Id)).ToList();

        return new(
            roads.Count,
            roads.Sum(road => LengthOf(network.Axis(road.Id).Span)) / MillimetresPerMetre,
            JunctionsTakenAway(network, sections, queued));
    }

    // [PREGUNTA: aplicada la recomendada] A junction is taken away if it has three live branches or more now and fewer
    // than three without what is marked; what is already in the queue counts as gone.
    private static int JunctionsTakenAway(
        PublishedRoadNetwork network, List<PublishedRoadSection> erased, IReadOnlyList<long> queued)
    {
        var leaving = queued.ToHashSet();
        var atNode = network.Sections.Where(section => RoadEditMarks.IsLive(section) && !leaving.Contains(section.Id))
            .SelectMany(section => EndsOf(section), (section, node) => (Node: node, Section: section))
            .ToLookup(end => end.Node, end => end.Section);
        var gone = erased.Select(section => section.Id).ToHashSet();

        return erased.SelectMany(EndsOf).Distinct().Count(node =>
            RoadEditMarks.BranchesAt(node, atNode[node]) >= BranchesOfAJunction
            && RoadEditMarks.BranchesAt(node, atNode[node].Where(section => !gone.Contains(section.Id)))
                < BranchesOfAJunction);
    }

    // Once each: the count of branches already sees both ends of a road closed on a node.
    private static IEnumerable<long> EndsOf(PublishedRoadSection section) =>
        section.Start == section.End ? [section.Start] : [section.Start, section.End];

    private static double LengthOf(ReadOnlySpan<TheGrass.Simulation.Geometry.Mm2> axis)
    {
        var length = 0.0;
        for (var i = 1; i < axis.Length; i++)
        {
            length += Math.Sqrt(RoadMagnet.SquaredDistance(axis[i - 1], axis[i]));
        }

        return length;
    }
}
