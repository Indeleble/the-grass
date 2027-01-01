using System;
using System.Numerics;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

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
/// Why something could not be done, to be said next to the cursor: the ids of the texts.
/// </summary>
public static class RoadEditReasons
{
    public const string TwoBranchNode = "tools.edit.two_branch_node";
    public const string WholeRoad = "tools.edit.whole_road";
    public const string NotErasable = "tools.edit.not_erasable";
    public const string PendingStrokes = "tools.edit.pending_strokes";
    public const string MarksPending = "tools.edit.marks_pending";
    public const string NothingThere = "tools.edit.nothing_there";

    /// <summary>The wall pointed at is already on its way out; the text of the mark of what waits.</summary>
    public const string WallQueued = "tools.mark.queued";
}

/// <summary>What the delete key marks built walls with.</summary>
/// <param name="Plan">The plan of the roads: with strokes in it no wall is marked.</param>
public sealed record RoadEditWalls(WallDemolitionController Controller, ToolPlan Plan)
{
    /// <summary>The ray of the camera through a point of the screen; none while the host does not give it.</summary>
    public Func<ScreenPoint, CameraRay?>? RayUnder { get; init; }

    /// <summary>The first ground a ray meets, whatever its angle: it hides the walls beyond it. Null with none.</summary>
    public Func<CameraRay, Vector3?>? GroundOn { get; init; }

    /// <summary>How far from the camera a wall is pointed at.</summary>
    public double ReachM { get; init; } = double.PositiveInfinity;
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

    // What the highlight was asked with and what it gave.
    private (Query? Query, RoadSelection Result) _hovered;

    // What was last under the cursor, and the section there, looked for only when the target is asked for.
    private Query? _under;
    private (Query? Query, RoadSelection Section) _pointed;

    /// <summary>What marks walls; none while the host does not offer it.</summary>
    public RoadEditWalls? Walls { get; init; }

    /// <summary>Why deleting marked nothing.</summary>
    public event Action<string>? Refused;

    /// <summary>Asks to confirm: nothing is sent from here.</summary>
    public event Action? ConfirmRequested;

    /// <summary>What the delete key acts on: what is selected or, with nothing selected, the section under the last
    /// cursor told. None outside Edit.</summary>
    public RoadSelection Target
    {
        get
        {
            if (!IsEditing)
            {
                return default;
            }

            if (sight.Selected.Kind != RoadSelectionKind.None)
            {
                return sight.Selected;
            }

            if (_under != _pointed.Query)
            {
                _pointed = (_under, SectionAt(_under));
            }

            return _pointed.Section;
        }
    }

    private bool IsEditing => selector.Active == ToolKind.Roads && selector.ActiveSubTool == SubTool.Edit;

    /// <summary>Selects what is under the point. A double click is two of these.</summary>
    /// <returns>True if the click was the tool's: the roads tool is in Edit.</returns>
    public bool Click(ScreenPoint point)
    {
        if (!IsEditing)
        {
            return false;
        }

        if (QueryAt(point) is { } query)
        {
            sight.Select(Answer(query));
        }

        return true;
    }

    /// <summary>Highlights what a click would select. Called every frame, so it only asks again when what it asks
    /// with changes.</summary>
    /// <param name="cursor">Null when the cursor is over the interface or out of the window.</param>
    public void Hover(ScreenPoint? cursor)
    {
        _under = IsEditing ? QueryAt(cursor) : null;
        if (_under is not { } query)
        {
            sight.Highlight(default);
            return;
        }

        // The highlight is compared too: the sight lets it go on its own.
        if (query != _hovered.Query || sight.Highlighted != _hovered.Result)
        {
            _hovered = (query, Answer(query));
            sight.Highlight(_hovered.Result);
        }
    }

    /// <summary>Marks what is selected to be erased; with nothing selected, the section under the cursor.</summary>
    /// <returns>True if the key was the tool's.</returns>
    public bool Delete(ScreenPoint? cursor)
    {
        if (!IsEditing)
        {
            return false;
        }

        // The cursor may have moved since the last frame.
        _under = QueryAt(cursor);
        var face = WallFaceAt(cursor);

        // [PREGUNTA: aplicada la recomendada] A wall seen under the cursor wins over the road it hides; what was
        // selected with a click wins over both.
        var target = face is not null && sight.Selected.Kind == RoadSelectionKind.None ? default : Target;
        var reason = target.Kind != RoadSelectionKind.None ? ReasonOf(edit.Mark(target))
            : Walls is { } walls ? MarkWall(walls, face ?? GroundAt(cursor))
            : RoadEditReasons.NothingThere;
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

    private Vector3? GroundAt(ScreenPoint? cursor) => cursor is { } point ? picking.GroundUnder(point) : null;

    // The point of a wall seen under the cursor, above the ground it stands on; null with none.
    private Vector3? WallFaceAt(ScreenPoint? cursor) =>
        cursor is { } point && Walls is { RayUnder: { } rayUnder } walls && rayUnder(point) is { } ray
            ? walls.Controller.FaceUnder(ray, picking.GroundUnder(point))
            : null;

    // Why no wall was marked there; null if one was. [PREGUNTA: aplicada la recomendada] As with roads, no wall is
    // marked over strokes not yet confirmed.
    private string? MarkWall(RoadEditWalls walls, Vector3? aimed)
    {
        if (walls.Plan.HasContent)
        {
            return RoadEditReasons.PendingStrokes;
        }

        if (aimed is not { } at || !walls.Controller.Mark(ToMillimetres(at), RadiusMmAt(at)))
        {
            return RoadEditReasons.NothingThere;
        }

        return walls.Controller.IsQueued(ToMillimetres(at), RadiusMmAt(at)) ? RoadEditReasons.WallQueued : null;
    }

    // Null with no cursor, no network or no ground under it.
    private Query? QueryAt(ScreenPoint? cursor) =>
        cursor is { } point && sight.Network is { } network && picking.GroundUnder(point) is { } ground
            ? new(network, ToMillimetres(ground), RadiusMmAt(ground), sight.Selected)
            : null;

    private RoadSelection Answer(Query query) =>
        RoadEditSelection.Click(
            query.Network,
            query.Ground,
            new(query.RadiusMm, picking.MinNodeSpacingMm, picking.FootbridgeTypeId),
            query.Selected);

    private static RoadSelection SectionAt(Query? under) =>
        under is { } query && RoadEditSelection.SectionUnder(query.Network, query.Ground, query.RadiusMm) is { } section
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

    // What is asked about what is under the cursor; the network is compared by reference.
    private readonly record struct Query(
        PublishedRoadNetwork Network, Mm2 Ground, int RadiusMm, RoadSelection Selected);
}
