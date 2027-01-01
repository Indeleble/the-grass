using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.HydraulicWorks;

namespace TheGrass.Presentation.Tools;

/// <summary>The text that says why a ditch cannot be dug: the key of each id of <see cref="DitchReasons"/>,
/// and that of the plan that changes nothing.</summary>
public static class DitchRejectionTexts
{
    private static readonly TextKey UnknownReasonKey = new("tools.reason.unknown");

    // Keys are written whole so the literals test can check each one.
    private static readonly FrozenDictionary<string, TextKey> KeysById = new Dictionary<string, TextKey>(StringComparer.Ordinal)
    {
        [DitchReasons.TooDeep] = new("tools.ditch_reason.ditch_too_deep"),
        [DitchReasons.FacesMismatch] = new("tools.ditch_reason.ditch_faces_mismatch"),
        [DitchReasons.UnknownType] = new("tools.ditch_reason.ditch_unknown_type"),
        [DitchReasons.CurveTooTight] = new("tools.ditch_reason.ditch_curve_too_tight"),
        [DitchReasons.OutsideMap] = new("tools.ditch_reason.ditch_outside_map"),
        [DitchReasons.FaceHasChannel] = new("tools.ditch_reason.ditch_face_has_channel"),
        [DitchReasons.FaceOccupied] = new("tools.ditch_reason.ditch_face_occupied"),
        [DitchReasons.FaceTooLong] = new("tools.ditch_reason.ditch_face_too_long"),
        [DitchReasons.FaceTooShort] = new("tools.ditch_reason.ditch_face_too_short"),
        [DitchReasons.WithoutFaces] = new("tools.ditch_reason.ditch_without_faces"),
        [DitchReasons.NegativeSlope] = new("tools.ditch_reason.ditch_negative_slope"),
        [DitchReasons.FixedBedsUnsupported] = new("tools.ditch_reason.ditch_fixed_beds_unsupported"),
        [DitchReasons.RefusedByTheGround] = new("tools.ditch_reason.ditch_refused_by_the_ground"),
        [DitchReasons.FaceUnderWorks] = new("tools.ditch_reason.ditch_face_under_works"),
        [DitchReasons.FaceInWall] = new("tools.ditch_reason.ditch_face_in_wall"),
        [DitchReasons.WidthOutOfRange] = new("tools.ditch_reason.ditch_width_out_of_range"),
        [DitchReasons.DepthOutOfRange] = new("tools.ditch_reason.ditch_depth_out_of_range"),
        [DitchReasons.IntakeOutOfRange] = new("tools.ditch_reason.ditch_intake_out_of_range"),
        [DitchReasons.MouthWithoutHole] = new("tools.ditch_reason.ditch_mouth_without_hole"),
        [DitchReasons.FaceInStockpile] = new("tools.ditch_reason.ditch_face_in_stockpile"),
        [DitchPreview.PlanChangesNothing] = new("tools.ditch_reason.plan_changes_nothing"),
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <param name="id">The id of a reason; one nobody here knows, such as a mod's, has the general text.</param>
    public static TextKey Of(string id) =>
        id is not null && KeysById.TryGetValue(id, out var key) ? key : UnknownReasonKey;

    /// <summary>The text of the code an order was rejected with; a common reason has the general one.</summary>
    public static TextKey Of(ReasonCode code) =>
        DitchReasons.TryRead(code, out var reason, out _) ? Of(reason) : UnknownReasonKey;
}
