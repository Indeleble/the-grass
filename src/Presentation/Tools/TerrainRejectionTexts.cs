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
    private static readonly TextKey UnknownReasonKey = new("tools.reason.unknown");

    // The ids of the glossary: those of the work order and the two of the evaluator. malformed_order is left out on
    // purpose, no tool can draw such an order, so it has the general text. Not "tools.reason.": the roads already use
    // it, and the id slope_too_steep would take the text of a road. Keys are written whole so the literals test can
    // check each one.
    private static readonly FrozenDictionary<string, TextKey> KeysById = new Dictionary<string, TextKey>(StringComparer.Ordinal)
    {
        ["not_on_map"] = new("tools.terrain_reason.not_on_map"),
        ["building_in_footprint"] = new("tools.terrain_reason.building_in_footprint"),
        ["hydraulic_work"] = new("tools.terrain_reason.hydraulic_work"),
        ["overlaps_work_order"] = new("tools.terrain_reason.overlaps_work_order"),
        ["batter_does_not_land"] = new("tools.terrain_reason.batter_does_not_land"),
        ["slope_too_steep"] = new("tools.terrain_reason.slope_too_steep"),
        ["unknown_wall_material"] = new("tools.terrain_reason.unknown_wall_material"),
        ["wall_without_support"] = new("tools.terrain_reason.wall_without_support"),
        ["wall_too_high"] = new("tools.terrain_reason.wall_too_high"),
        ["cell_already_walled"] = new("tools.terrain_reason.cell_already_walled"),
        ["wall_too_low"] = new("tools.terrain_reason.wall_too_low"),
        [TerraformingPlanEvaluator.PlanChangesNothing] = new("tools.terrain_reason.plan_changes_nothing"),
        [TerraformingPlanEvaluator.SegmentNotExcavated] = new("tools.terrain_reason.segment_not_excavated"),
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <param name="id">The id of the reason in the glossary; one nobody here knows, such as a mod's, has the general text.</param>
    public static TextKey Of(string id) =>
        id is not null && KeysById.TryGetValue(id, out var key) ? key : UnknownReasonKey;
}
