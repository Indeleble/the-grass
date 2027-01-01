using System;
using System.Diagnostics.CodeAnalysis;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>Stable ids of why a ditch cannot be traced, shared by the handler and the tool.</summary>
public static class DitchReasons
{
    /// <summary>A face would be cut deeper than its type allows. Parameter: the place of the face in the chain.</summary>
    public const string TooDeep = "ditch_too_deep";

    /// <summary>The faces of the command are not those its stroke resolves to.</summary>
    public const string FacesMismatch = "ditch_faces_mismatch";

    public const string UnknownType = "ditch_unknown_type";

    /// <summary>An arc bends tighter than its type allows.</summary>
    public const string CurveTooTight = "ditch_curve_too_tight";

    public const string OutsideMap = "ditch_outside_map";

    /// <summary>A face has a ditch already, or the stroke passes it twice.</summary>
    public const string FaceHasChannel = "ditch_face_has_channel";

    /// <summary>A dirt road or a building is on a cell of the face.</summary>
    public const string FaceOccupied = "ditch_face_occupied";
    public const string FaceTooLong = "ditch_face_too_long";

    /// <summary>A face so short that the water would see no length in it.</summary>
    public const string FaceTooShort = "ditch_face_too_short";

    /// <summary>The stroke never leaves its cell.</summary>
    public const string WithoutFaces = "ditch_without_faces";

    public const string NegativeSlope = "ditch_negative_slope";
    public const string FixedBedsUnsupported = "ditch_fixed_beds_unsupported";
    public const string RefusedByTheGround = "ditch_refused_by_the_ground";

    /// <summary>A work order that is not finished holds a cell of the face.</summary>
    public const string FaceUnderWorks = "ditch_face_under_works";

    /// <summary>A wall stands on a cell of the face: a ditch only passes under one as a conduit.</summary>
    public const string FaceInWall = "ditch_face_in_wall";

    /// <summary>The width chosen is out of the range of its type.</summary>
    public const string WidthOutOfRange = "ditch_width_out_of_range";

    /// <summary>The depth chosen is out of the range of its type.</summary>
    public const string DepthOutOfRange = "ditch_depth_out_of_range";

    /// <summary>The bed fixed on the first face, where the water comes in, is too shallow or too deep.</summary>
    public const string IntakeOutOfRange = "ditch_intake_out_of_range";

    /// <summary>An end marked as a mouth has no hollow: its outer cell is not lower than that of the land.</summary>
    public const string MouthWithoutHole = "ditch_mouth_without_hole";

    /// <summary>A stockpile, empty or not, is on a cell of the face.</summary>
    public const string FaceInStockpile = "ditch_face_in_stockpile";

    // A command is rejected with a number, which the order log keeps: new ids are added at the end.
    private static readonly string[] Numbered =
    [
        TooDeep, FacesMismatch, UnknownType, CurveTooTight, OutsideMap, FaceHasChannel, FaceOccupied, FaceTooLong,
        FaceTooShort, WithoutFaces, NegativeSlope, FixedBedsUnsupported, RefusedByTheGround,
        FaceUnderWorks, FaceInWall, WidthOutOfRange, DepthOutOfRange, IntakeOutOfRange, MouthWithoutHole,
        FaceInStockpile,
    ];

    // A code is the number of the reason plus this for each trace before the one at fault. Fixed for good, as the
    // order log keeps the codes, and far above how many ids there can be.
    // [PREGUNTA: the recommended option is applied: the trace travels in the number, as the result of a command has
    // no other field for it.]
    private const int CodesPerTrace = 1_000;

    /// <summary>The code a command is rejected with for that id.</summary>
    /// <param name="reason">One of these ids.</param>
    /// <param name="trace">The place in the order of the trace at fault, from 0.</param>
    /// <exception cref="ArgumentException">Not one of these ids.</exception>
    public static ReasonCode CodeOf(string reason, int trace = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(trace);

        var index = Array.IndexOf(Numbered, reason);

        return index >= 0
            ? new ReasonCode((trace * CodesPerTrace) + index + 1)
            : throw new ArgumentException($"'{reason}' is not a reason of the ditches.", nameof(reason));
    }

    /// <summary>The inverse of <see cref="CodeOf"/>, for whoever shows why an order was rejected.</summary>
    /// <param name="code">What a <c>ditches.build</c> was rejected with.</param>
    /// <param name="reason">One of these ids; null if the code is of none.</param>
    /// <param name="trace">The place in the order of the trace at fault, from 0.</param>
    /// <returns>Whether the code is of one of these ids: the common reasons are not.</returns>
    public static bool TryRead(ReasonCode code, [NotNullWhen(true)] out string? reason, out int trace)
    {
        var (place, number) = Math.DivRem(code.Id, CodesPerTrace);
        var isOfTheDitches = code.Id > 0 && number > 0 && number <= Numbered.Length;
        (reason, trace) = isOfTheDitches ? (Numbered[number - 1], place) : (null, 0);

        return isOfTheDitches;
    }
}
