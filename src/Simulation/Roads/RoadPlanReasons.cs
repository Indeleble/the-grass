namespace TheGrass.Simulation.Roads;

/// <summary>The stable codes of the reasons the roads evaluator gives (ADR-0026; glossary of identifiers).</summary>
public static class RoadPlanReasons
{
    /// <summary>Not buildable: a new node closer than the minimum spacing to another one. Parameter: distance in mm.</summary>
    public const string NodeSpacing = "node_spacing";

    /// <summary>Not buildable: a ring of fewer than three nodes. Parameter: its nodes.</summary>
    public const string MinRing = "min_ring";

    /// <summary>Not buildable: surfaces that touch without a common node. Parameter: the other section id.</summary>
    public const string Overlap = "overlap";

    /// <summary>Adjusted: the stroke was moved onto a nearby node and joins it. Parameter: the node id.</summary>
    public const string JoinedNode = "joined_node";

    /// <summary>Adjusted: the stroke runs along an existing road, which it reuses. Parameter: the section id.</summary>
    public const string ReusedRoad = "reused_road";
}
