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

/// <summary>What is under the cursor in Edit (drawing tools, rule 15). Pure.</summary>
public static class RoadEditSelection
{
    /// <summary>What a click on that point of the ground selects, given what is already selected.</summary>
    public static RoadSelection Click(
        PublishedRoadNetwork network, Mm2 ground, RoadEditRules rules, RoadSelection current) => default;

    /// <summary>The section under the cursor, without the priority of the nodes: what deleting points at.</summary>
    public static long? SectionUnder(PublishedRoadNetwork network, Mm2 ground, int radiusMm) => null;
}
