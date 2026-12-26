using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

public enum RoadSelectionKind
{
    None,
    Node,
    Section,
    Road,
}

/// <summary>What Edit has selected: a node, a section or a whole road, by its published id.</summary>
public readonly record struct RoadSelection(RoadSelectionKind Kind, long Id);

/// <param name="SelectionRadiusMm">How far from the cursor something is still under it.</param>
/// <param name="MinNodeSpacingMm">`min_node_spacing_m`, in millimetres.</param>
/// <param name="FootbridgeTypeId">The road type of the footbridges, when the content has one.</param>
public readonly record struct RoadEditRules(int SelectionRadiusMm, int MinNodeSpacingMm, int? FootbridgeTypeId);

/// <summary>
/// What is under the cursor in Edit (drawing tools, rule 15). Only live sections and their nodes count, which
/// are the ones the chunk index of the network answers with. Pure.
/// </summary>
public static class RoadEditSelection
{
    /// <summary>What a click on that point of the ground selects, given what is already selected.</summary>
    public static RoadSelection Click(
        PublishedRoadNetwork network, Mm2 ground, RoadEditRules rules, RoadSelection current)
    {
        ArgumentNullException.ThrowIfNull(network);
        var radius = rules.SelectionRadiusMm;
        if (NearestNode(network, ground, radius, Squared(radius)) is { } node)
        {
            return new(RoadSelectionKind.Node, node);
        }

        var under = SectionsUnder(network, ground, rules.SelectionRadiusMm);

        // A point of the axis closer than the spacing to a node of the network, of its section or not, is that
        // node: the spacing itself is already far enough.
        var spacing = rules.MinNodeSpacingMm;

        return Nearest(under) is { } hit
            && NearestNode(network, hit.Foot, spacing, Squared(spacing) - 1) is { } end
            ? new(RoadSelectionKind.Node, end)
            : SectionOrRoad(under, SelectedRoads(network, current), rules.FootbridgeTypeId);
    }

    /// <summary>The section under the cursor, without the priority of the nodes: what deleting points at.</summary>
    public static long? SectionUnder(PublishedRoadNetwork network, Mm2 ground, int radiusMm)
    {
        ArgumentNullException.ThrowIfNull(network);

        return Nearest(SectionsUnder(network, ground, radiusMm))?.Section.Id;
    }

    private static RoadSelection SectionOrRoad(List<Under> under, HashSet<long> selected, int? footbridgeTypeId)
    {
        if (Nearest(under.Where(hit => selected.Contains(hit.Section.Road))) is { } own)
        {
            return new(RoadSelectionKind.Section, own.Section.Id);
        }

        if (Nearest(under.Where(hit => hit.Section.TypeId != footbridgeTypeId)) is { } other)
        {
            return new(RoadSelectionKind.Road, other.Section.Road);
        }

        // Only footbridges are left.
        return Nearest(under) is { } deck ? new(RoadSelectionKind.Section, deck.Section.Id) : default;
    }

    // The road itself, the one of the section or every one with a live section at the node.
    private static HashSet<long> SelectedRoads(PublishedRoadNetwork network, RoadSelection current) =>
        current.Kind switch
        {
            RoadSelectionKind.Road => [current.Id],
            RoadSelectionKind.Section => [network.Section(current.Id).Road],
            RoadSelectionKind.Node => [.. SectionsAt(network, current.Id).Select(section => section.Road)],
            _ => [],
        };

    private static IEnumerable<PublishedRoadSection> SectionsAt(PublishedRoadNetwork network, long node)
    {
        var at = network.Node(node).Position;

        return network.SectionsNear(at, at)
            .Select(network.Section)
            .Where(section => section.Start == node || section.End == node);
    }

    // Among the nodes of the live sections: the nearest within the distance and, at the same one, the lower id.
    private static long? NearestNode(PublishedRoadNetwork network, Mm2 point, int reachMm, long maxSquared) =>
        Around(network, point, reachMm)
            .SelectMany(id => new[] { network.Section(id).Start, network.Section(id).End })
            .Select(id => (Distance: SquaredDistance(point, network.Node(id).Position), Id: id))
            .Where(found => found.Distance <= maxSquared)
            .Order()
            .Select(found => (long?)found.Id)
            .FirstOrDefault();

    private static List<Under> SectionsUnder(PublishedRoadNetwork network, Mm2 ground, int radiusMm)
    {
        var halfWidest = network.Sections.Select(section => section.WidthMm / 2).DefaultIfEmpty().Max();
        var under = new List<Under>();
        foreach (var section in Around(network, ground, radiusMm + halfWidest).Select(network.Section))
        {
            if (AxisQueries.ClosestPointOnAxis(
                ground, [new AxisCandidate(section.Id, network.Axis(section.Id))], radiusMm + (section.WidthMm / 2))
                is { } foot)
            {
                under.Add(new(section, foot.Position, foot.SquaredDistanceMm2));
            }
        }

        return under;
    }

    private static IReadOnlyList<long> Around(PublishedRoadNetwork network, Mm2 point, int reachMm) =>
        network.SectionsNear(new(point.X - reachMm, point.Z - reachMm), new(point.X + reachMm, point.Z + reachMm));

    // The nearer axis and, at the same distance, the lower id.
    private static Under? Nearest(IEnumerable<Under> under) =>
        under.OrderBy(hit => hit.SquaredDistance).ThenBy(hit => hit.Section.Id)
            .Select(hit => (Under?)hit)
            .FirstOrDefault();

    private static long Squared(int millimetres) => (long)millimetres * millimetres;

    private static long SquaredDistance(Mm2 first, Mm2 second)
    {
        var (x, z) = ((long)first.X - second.X, (long)first.Z - second.Z);

        return (x * x) + (z * z);
    }

    // A live section under the cursor and the point of its axis closest to it.
    private readonly record struct Under(PublishedRoadSection Section, Mm2 Foot, long SquaredDistance);
}
