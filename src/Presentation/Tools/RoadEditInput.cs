using System;
using System.Numerics;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;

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

    // What a click was asked with and what it would select.
    private (Query? Query, RoadSelection Result) _hovered;

    // What was last under the cursor, and the section there, looked for only when the target is asked for.
    private Aim _aim;
    private (Query? Query, RoadSelection Section) _pointed;

    /// <summary>What marks walls; none while the host does not offer it.</summary>
    public RoadEditWalls? Walls { get; init; }

    /// <summary>Why deleting marked nothing.</summary>
    public event Action<string>? Refused;

    /// <summary>Asks to confirm: nothing is sent from here.</summary>
    public event Action? ConfirmRequested;

    /// <summary>What the delete key acts on: what is selected or, with nothing selected, the section under the last
    /// cursor told. None outside Edit, or when it acts on a wall.</summary>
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

            // [PREGUNTA: aplicada la recomendada] A wall seen under the cursor wins over the road it hides; what was
            // selected with a click wins over both.
            if (_aim.Face is not null)
            {
                return default;
            }

            if (_aim.Roads != _pointed.Query)
            {
                _pointed = (_aim.Roads, SectionAt(_aim.Roads));
            }

            return _pointed.Section;
        }
    }

    /// <summary>The wall the delete key acts on, under the last cursor told; null when it acts on a road or on
    /// nothing.</summary>
    public WallId? TargetWall =>
        IsEditing && Target.Kind == RoadSelectionKind.None && Walls is { } walls && _aim.Wall is { } at
            ? walls.Controller.WallAt(ToMillimetres(at), RadiusMmAt(at))
            : null;

    private bool IsEditing => selector.Active == ToolKind.Roads && selector.ActiveSubTool == SubTool.Edit;

    /// <summary>Selects what is under the point. A double click is two of these.</summary>
    /// <returns>True if the click was the tool's: the roads tool is in Edit.</returns>
    public bool Click(ScreenPoint point)
    {
        if (!IsEditing)
        {
            return false;
        }

        if (AimAt(point).Roads is { } query)
        {
            sight.Select(Answer(query));
        }

        return true;
    }

    /// <summary>Highlights what a click would select, or nothing with a wall seen in front. Called every frame, so it
    /// only asks again when what it asks with changes.</summary>
    /// <param name="cursor">Null when the cursor is over the interface or out of the window.</param>
    public void Hover(ScreenPoint? cursor)
    {
        _aim = IsEditing ? AimAt(cursor) : default;
        sight.Highlight(_aim.Face is null ? ClickedAt(_aim.Roads) : default);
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
        _aim = AimAt(cursor);
        var target = Target;
        var reason = target.Kind != RoadSelectionKind.None ? ReasonOf(edit.Mark(target))
            : Walls is { } walls ? MarkWall(walls)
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

    private Aim AimAt(ScreenPoint? cursor)
    {
        if (cursor is not { } point)
        {
            return default;
        }

        var ground = picking.GroundUnder(point);
        if (Walls is not { RayUnder: { } rayUnder } walls || rayUnder(point) is not { } ray)
        {
            return new(QueryAt(ground), null, ground);
        }

        var groundM = walls.GroundOn?.Invoke(ray) is { } first ? Vector3.Distance(ray.Origin, first) : walls.ReachM;
        var faceM = walls.Controller.FaceOn(ray, Math.Min(groundM, walls.ReachM));

        // The ground and the walls beyond a deck are not what is seen.
        return DeckOn(ray, faceM ?? Math.Min(groundM, walls.ReachM)) is { } deckM
            ? new(QueryAt(PointOn(ray, deckM)), null, null)
            : new(QueryAt(ground), faceM is { } seenM ? PointOn(ray, seenM) : null, ground);
    }

    private static Vector3 PointOn(CameraRay ray, float distance) => ray.Origin + (ray.Direction * distance);

    // How far along the ray the nearest deck of a footbridge is; null with none before that distance. It runs every
    // frame: by index and over the axis itself, so that it allocates nothing.
    private float? DeckOn(CameraRay ray, double reachM)
    {
        if (sight.Network is not { } network)
        {
            return null;
        }

        float? nearest = null;
        for (var row = 0; row < network.Sections.Count; row++)
        {
            var section = network.Sections[row];
            if (section.TypeId == picking.FootbridgeTypeId
                && RoadFieldSection.KindOf(section.State, section.HasStarted) == RoadFieldKind.Built
                && MeetsDeck(ray, network, section) is { } met
                && met < reachM
                && !(met >= nearest))
            {
                nearest = met;
            }
        }

        return nearest;
    }

    // How far along the ray it meets the top of the deck, a straight ramp between its two nodes; null if it does not.
    private static float? MeetsDeck(CameraRay ray, PublishedRoadNetwork network, PublishedRoadSection section)
    {
        var axis = network.Axis(section.Id).Span;
        var lengthM = 0f;
        for (var index = 1; index < axis.Length; index++)
        {
            lengthM += Vector2.Distance(PlanCut.MetresOf(axis[index - 1]), PlanCut.MetresOf(axis[index]));
        }

        var (startM, endM) = (HeightM(network.Node(section.Start)), HeightM(network.Node(section.End)));
        var halfWidthM = section.WidthMm / (float)MillimetresPerMetre / 2;
        var passedM = 0f;
        float? nearest = null;
        for (var index = 1; index < axis.Length; index++)
        {
            var (start, end) = (PlanCut.MetresOf(axis[index - 1]), PlanCut.MetresOf(axis[index]));
            var sideM = Vector2.Distance(start, end);

            // A repeated point leaves a side with no direction.
            if (sideM > 0)
            {
                var risePerM = (endM - startM) / lengthM;
                var from = new Vector3(start.X, startM + (risePerM * passedM), start.Y);
                var along = (end - start) / sideM;
                if (MeetsRamp(ray, from, along, risePerM, new(sideM, halfWidthM)) is { } met && !(met >= nearest))
                {
                    nearest = met;
                }

                passedM += sideM;
            }
        }

        return nearest;
    }

    // How far along the ray it meets a flat ramp; null if it does not. The size is its length and half its width.
    private static float? MeetsRamp(CameraRay ray, Vector3 from, Vector2 along, float risePerM, Vector2 size)
    {
        var offset = ray.Origin - from;
        var (offsetPlan, stepPlan) = (new Vector2(offset.X, offset.Z), new Vector2(ray.Direction.X, ray.Direction.Z));
        var falling = ray.Direction.Y - (risePerM * Vector2.Dot(stepPlan, along));
        if (falling == 0)
        {
            return null;
        }

        var met = ((risePerM * Vector2.Dot(offsetPlan, along)) - offset.Y) / falling;
        var at = offsetPlan + (stepPlan * met);
        var (alongM, acrossM) = (Vector2.Dot(at, along), (at.X * along.Y) - (at.Y * along.X));
        return met >= 0 && alongM >= 0 && alongM <= size.X && Math.Abs(acrossM) <= size.Y ? met : null;
    }

    private static float HeightM(PublishedRoadNode node) =>
        node.HeightTenthMm / TerrainHeightSampler.ElevationUnitsPerMetre;

    // Why no wall was marked there; null if one was. [PREGUNTA: aplicada la recomendada] As with roads, no wall is
    // marked over strokes not yet confirmed.
    private string? MarkWall(RoadEditWalls walls)
    {
        if (walls.Plan.HasContent)
        {
            return RoadEditReasons.PendingStrokes;
        }

        if (_aim.Wall is not { } at || !walls.Controller.Mark(ToMillimetres(at), RadiusMmAt(at)))
        {
            return RoadEditReasons.NothingThere;
        }

        return TargetWall is { } wall && walls.Controller.IsQueued(wall) ? RoadEditReasons.WallQueued : null;
    }

    // Null with no network or no ground.
    private Query? QueryAt(Vector3? under) =>
        sight.Network is { } network && under is { } ground
            ? new(network, ToMillimetres(ground), RadiusMmAt(ground), sight.Selected)
            : null;

    private RoadSelection ClickedAt(Query? under)
    {
        if (under is { } query && query != _hovered.Query)
        {
            _hovered = (query, Answer(query));
        }

        return under is null ? default : _hovered.Result;
    }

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

    // What is under the cursor: what the roads are asked with, the face of a wall seen there and the ground, which is
    // none with the deck of a footbridge before it.
    private readonly record struct Aim(Query? Roads, Vector3? Face, Vector3? Ground)
    {
        // Where a wall is looked for.
        public Vector3? Wall => Face ?? Ground;
    }

    // What is asked about what is under the cursor; the network is compared by reference.
    private readonly record struct Query(
        PublishedRoadNetwork Network, Mm2 Ground, int RadiusMm, RoadSelection Selected);
}
