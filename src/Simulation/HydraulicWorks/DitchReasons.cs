using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>Stable ids of why a ditch cannot be traced, shared by the handler and the tool.</summary>
public static class DitchReasons
{
    /// <summary>A face would be cut deeper than its type allows. Parameter: the place of the face in the chain.</summary>
    public const string TooDeep = "ditch_too_deep";

    public const string FacesMismatch = "ditch_faces_mismatch";
    public const string UnknownType = "ditch_unknown_type";
    public const string CurveTooTight = "ditch_curve_too_tight";
    public const string OutsideMap = "ditch_outside_map";
    public const string FaceHasChannel = "ditch_face_has_channel";
    public const string FaceOccupied = "ditch_face_occupied";
    public const string FaceTooLong = "ditch_face_too_long";
    public const string FaceTooShort = "ditch_face_too_short";
    public const string WithoutFaces = "ditch_without_faces";
    public const string NegativeSlope = "ditch_negative_slope";
    public const string FixedBedsUnsupported = "ditch_fixed_beds_unsupported";
    public const string RefusedByTheGround = "ditch_refused_by_the_ground";

    public static ReasonCode CodeOf(string reason) => ReasonCode.None;
}
