using System;
using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Presentation.Tools;

/// <summary>What Edit needs to know what is under a point of the screen.</summary>
/// <param name="SelectionRadiusPx">`min_selection_radius_px`.</param>
/// <param name="MinNodeSpacingMm">`min_node_spacing_m`, in millimetres.</param>
/// <param name="FootbridgeTypeId">The road type of the footbridges, when the content has one.</param>
public sealed record RoadEditPicking(
    Func<ScreenPoint, Vector3?> GroundUnder,
    Func<Vector3, double> MetresPerPixelAt,
    double SelectionRadiusPx,
    int MinNodeSpacingMm,
    int? FootbridgeTypeId);

/// <summary>
/// Why something could not be done, to be said next to the cursor: the ids of the texts, which story 141 adds to the
/// languages.
/// </summary>
public static class RoadEditReasons
{
    public const string TwoBranchNode = "tools.edit.two_branch_node";
    public const string WholeRoad = "tools.edit.whole_road";
    public const string NotErasable = "tools.edit.not_erasable";
    public const string PendingStrokes = "tools.edit.pending_strokes";
    public const string MarksPending = "tools.edit.marks_pending";
    public const string NothingThere = "tools.edit.nothing_there";
}

/// <summary>
/// What the click, the cursor, the delete key and Enter do with the roads tool in Edit (drawing tools, rules 4 and 15).
/// Going back is of the selector, through <see cref="RoadToolSlot"/>. It belongs to the view thread.
/// </summary>
public sealed class RoadEditInput(
    ToolSelector selector, RoadEditSight sight, RoadEditController edit, RoadEditPicking picking)
{
    // Universal: the ground is in metres and the network in the millimetres of ADR-0016 D2.
    private const double MillimetresPerMetre = 1000;

    /// <summary>Why deleting marked nothing.</summary>
    public event Action<string>? Refused;

    /// <summary>Asks to confirm: nothing is sent from here.</summary>
    public event Action? ConfirmRequested;

    private bool IsEditing => selector.Active == ToolKind.Roads && selector.ActiveSubTool == SubTool.Edit;

    /// <summary>Selects what is under the point. A double click is two of these.</summary>
    /// <returns>True if the click was the tool's: the roads tool is in Edit.</returns>
    public bool Click(ScreenPoint point)
    {
        if (!IsEditing)
        {
            return false;
        }

        if (Under(point) is { } selection)
        {
            sight.Select(selection);
        }

        return true;
    }

    /// <summary>Highlights what a click would select.</summary>
    /// <param name="cursor">Null when the cursor is over the interface or out of the window.</param>
    public void Hover(ScreenPoint? cursor) =>
        sight.Highlight(IsEditing && cursor is { } point ? Under(point) ?? default : default);

    /// <summary>Marks what is selected to be erased; with nothing selected, the section under the cursor.</summary>
    /// <returns>True if the key was the tool's.</returns>
    public bool Delete(ScreenPoint? cursor)
    {
        if (!IsEditing)
        {
            return false;
        }

        var selection = sight.Selected.Kind != RoadSelectionKind.None ? sight.Selected : SectionAt(cursor);
        var reason = selection.Kind == RoadSelectionKind.None
            ? RoadEditReasons.NothingThere
            : ReasonOf(edit.Mark(selection));
        if (reason is { } told)
        {
            Refused?.Invoke(told);
        }

        return true;
    }

    /// <summary>Enter.</summary>
    /// <returns>True if the key was the tool's.</returns>
    public bool Confirm()
    {
        if (!IsEditing)
        {
            return false;
        }

        ConfirmRequested?.Invoke();
        return true;
    }

    // Null with no network or no ground under the point.
    private RoadSelection? Under(ScreenPoint point) =>
        sight.Network is { } network && picking.GroundUnder(point) is { } ground
            ? RoadEditSelection.Click(
                network,
                ToMillimetres(ground),
                new(RadiusMmAt(ground), picking.MinNodeSpacingMm, picking.FootbridgeTypeId),
                sight.Selected)
            : null;

    private RoadSelection SectionAt(ScreenPoint? cursor) =>
        cursor is { } point
        && sight.Network is { } network
        && picking.GroundUnder(point) is { } ground
        && RoadEditSelection.SectionUnder(network, ToMillimetres(ground), RadiusMmAt(ground)) is { } section
            ? new(RoadSelectionKind.Section, section)
            : default;

    private int RadiusMmAt(Vector3 ground) => Millimetres(picking.SelectionRadiusPx * picking.MetresPerPixelAt(ground));

    private static Mm2 ToMillimetres(Vector3 ground) => new(Millimetres(ground.X), Millimetres(ground.Z));

    private static int Millimetres(double metres) =>
        checked((int)Math.Round(metres * MillimetresPerMetre, MidpointRounding.AwayFromZero));

    private static string? ReasonOf(EraseRefusal refusal) => refusal switch
    {
        EraseRefusal.None => null,
        EraseRefusal.NothingThere => RoadEditReasons.NothingThere,
        EraseRefusal.PendingStrokes => RoadEditReasons.PendingStrokes,
        EraseRefusal.WholeRoad => RoadEditReasons.WholeRoad,
        EraseRefusal.TwoBranchNode => RoadEditReasons.TwoBranchNode,
        EraseRefusal.NotErasable => RoadEditReasons.NotErasable,
        _ => throw new ArgumentOutOfRangeException(nameof(refusal), refusal, "Unknown refusal."),
    };
}
