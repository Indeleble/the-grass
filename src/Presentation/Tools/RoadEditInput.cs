using System;
using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Text;

namespace TheGrass.Presentation.Tools;

/// <summary>What Edit needs to know what is under a point of the screen.</summary>
/// <param name="SelectionRadiusPx">`min_selection_radius_px`.</param>
public sealed record RoadEditPicking(
    Func<ScreenPoint, Vector3?> GroundUnder,
    Func<Vector3, double> MetresPerPixelAt,
    double SelectionRadiusPx,
    int MinNodeSpacingMm,
    int? FootbridgeTypeId);

/// <summary>Why something could not be done, to be said next to the cursor.</summary>
public static class RoadEditReasons
{
    public static readonly TextKey TwoBranchNode = new("tools.edit.two_branch_node");
    public static readonly TextKey WholeRoad = new("tools.edit.whole_road");
    public static readonly TextKey NotErasable = new("tools.edit.not_erasable");
    public static readonly TextKey PendingStrokes = new("tools.edit.pending_strokes");
    public static readonly TextKey MarksPending = new("tools.edit.marks_pending");
    public static readonly TextKey NothingThere = new("tools.edit.nothing_there");
}

public sealed class RoadEditInput(
    ToolSelector selector, RoadEditSight sight, RoadEditController edit, RoadEditPicking picking)
{
#pragma warning disable CS0067 // Signatures only: the tests go first.
    public event Action<TextKey>? Refused;

    public event Action? ConfirmRequested;
#pragma warning restore CS0067

    public bool Click(ScreenPoint point) => throw new NotImplementedException($"{selector}{sight}{edit}{picking}");

    public void Hover(ScreenPoint? cursor) => throw new NotImplementedException();

    public bool Delete(ScreenPoint? cursor) => throw new NotImplementedException();

    public bool Confirm() => throw new NotImplementedException();
}
