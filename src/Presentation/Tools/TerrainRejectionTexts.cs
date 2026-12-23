using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// The text that says why a part of a terrain plan cannot be dug or is dug in part (story 088b3): the key of each id of
/// the glossary. The id of a rejected order comes from <c>WorkOrderRejections.IdOf</c>; those of the evaluator are its
/// own constants.
/// </summary>
public static class TerrainRejectionTexts
{
    // Not "tools.reason.": the roads already use it, and the id slope_too_steep would take the text of a road.
    private const string KeyPrefix = "tools.terrain_reason.";

    private static readonly TextKey UnknownReasonKey = new("tools.reason.unknown");

    // The ids of the glossary, one per reason code of the work order (1 to 10), the two of the evaluator and the one a
    // wall too low will give (story 088d0).
    private static readonly FrozenSet<string> KnownIds = new HashSet<string>(StringComparer.Ordinal)
    {
        "not_on_map",
        "building_in_footprint",
        "hydraulic_work",
        "overlaps_work_order",
        "batter_does_not_land",
        "slope_too_steep",
        "unknown_wall_material",
        "wall_without_support",
        "wall_too_high",
        "cell_already_walled",
        "wall_too_low",
        TerraformingPlanEvaluator.PlanChangesNothing,
        TerraformingPlanEvaluator.SegmentNotExcavated,
    }.ToFrozenSet(StringComparer.Ordinal);

    /// <param name="id">The id of the reason in the glossary; one nobody here knows, such as a mod's, has the general text.</param>
    public static TextKey Of(string id) =>
        id is not null && KnownIds.Contains(id) ? new TextKey(KeyPrefix + id) : UnknownReasonKey;
}
