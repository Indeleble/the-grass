using TheGrass.Simulation.Geometry;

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

    /// <summary>Not buildable: a piece whose axis comes back within its width of itself without a node there.
    /// Parameter: zero.</summary>
    public const string SelfOverlap = "self_overlap";

    /// <summary>Not buildable: two branches of a junction closer than their minimum angle. Parameters: their sections.</summary>
    public const string JunctionAngle = JunctionLimits.AngleReason;

    /// <summary>Not buildable: a junction of more branches than the maximum. Parameters: its branches and the maximum.</summary>
    public const string JunctionBranches = JunctionLimits.BranchesReason;

    /// <summary>Not buildable: steeper than the type allows. Parameters: from and to along the section, in mm.
    /// </summary>
    public const string SlopeTooSteep = "slope_too_steep";

    /// <summary>Not buildable: the ramp between the platform of a junction and the profile is steeper than the
    /// type allows. Parameters: from and to along the section, in mm, of the whole ramp.</summary>
    public const string RampTooSteep = "ramp_too_steep";

    /// <summary>Not buildable: the road ends before the ramp off a footbridge reaches the ground. Parameters: the
    /// length it has and the one it needs, in mm, rounded up; a need of zero if no length would do, the ground
    /// going away as fast as the ramp comes to it.</summary>
    public const string AccessTooShort = "access_too_short";

    /// <summary>Not buildable: the surface is too far from the ground. Parameters: from and to along the section,
    /// in mm; zero and zero for the platform of a junction.</summary>
    public const string TerrainAdjustment = "terrain_adjustment";

    /// <summary>Not buildable: an arc tighter than the minimum radius of its type. Parameters: the primitive of the
    /// stroke and the minimum radius in mm.</summary>
    public const string MinRadius = "min_radius";

    /// <summary>Not buildable: terraforming cannot do the earthworks of the section. Parameter: its reason.
    /// </summary>
    public const string EarthworksRejected = "earthworks_rejected";

    /// <summary>Adjusted: a width out of the range of its type, kept at its limit. Parameters: the width asked for
    /// and the one used, in mm.</summary>
    public const string AdjustedWidth = "adjusted_width";

    /// <summary>Adjusted: a node of a fixed grade is not at the height of the click or the one written.
    /// Parameters: the original and the adjusted height, in tenths of a millimetre.</summary>
    public const string AdjustedHeight = "adjusted_height";

    /// <summary>Adjusted: the stroke was moved onto a nearby node and joins it. Parameter: the node id.</summary>
    public const string JoinedNode = "joined_node";

    /// <summary>Adjusted: the stroke runs along an existing road, which it reuses. Parameter: the section id.</summary>
    public const string ReusedRoad = "reused_road";

    /// <summary>Not buildable: a T or an X on a section whose works have begun (under construction or blocked), or on the
    /// new works of a section being replaced. Parameter: the section id.</summary>
    public const string UnfinishedRoad = "unfinished_road";

    /// <summary>Not buildable: a junction on a section that is going to be replaced, or at a node whose only
    /// live section is one. Parameter: the section id.</summary>
    public const string RoadBeingReplaced = "road_being_replaced";

    /// <summary>Not buildable: the axis leaves the map. Parameter: zero.</summary>
    public const string OffMap = "off_map";

    /// <summary>Not buildable: the road on the ground or the platform of one of its junctions takes a cell with a canal
    /// on one of its faces. Only a footbridge crosses a ditch. Parameter: zero.</summary>
    public const string OnDitch = "on_ditch";
}
