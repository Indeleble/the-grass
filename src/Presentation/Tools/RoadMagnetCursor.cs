using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>The screen of the magnet as the cursor uses it: where the cursor aims, and the scale at a point.</summary>
public interface IMagnetCursorScreen : IMagnetScreen
{
    /// <summary>The cursor and the ground under it that the next questions are about.</summary>
    void Aim(ScreenPoint cursor, Vector3 ground);

    /// <summary>How many metres a pixel covers at a point of the ground (F3 of camera and controls).</summary>
    double MetresPerPixelAt(Mm2 point);
}

/// <summary>The projection of the camera of the frame, in metres of the world (camera and controls, rule 10).</summary>
public interface IMagnetProjection
{
    /// <returns>The point on screen, in pixels; null when the point is not in front of the camera.</returns>
    Vector2? ToScreen(Vector3 world);

    /// <summary>F3: how many metres a pixel covers at that point.</summary>
    double MetresPerPixelAt(Vector3 world);
}

/// <summary>
/// The screen of the magnet over a projection (story 045): turns the millimetres of the plan and the tenths of the
/// network into metres, each candidate at its height or, without one, on the terrain.
/// </summary>
/// <param name="terrainHeightM">The height of the terrain at a point, x and z in metres.</param>
public sealed class ProjectedMagnetScreen(IMagnetProjection projection, Func<float, float, float> terrainHeightM)
    : IMagnetCursorScreen
{
    // Universal: points are in millimetres and heights of the network in tenths of a millimetre (ADR-0016 D2).
    private const float MillimetresPerMetre = 1000f;
    private const float TenthMillimetresPerMetre = 10_000f;

    private Vector2 _cursor;
    private Vector3 _ground;

    public double MetresPerPixelAtCursor => projection.MetresPerPixelAt(_ground);

    public void Aim(ScreenPoint cursor, Vector3 ground) => (_cursor, _ground) = (new Vector2(cursor.X, cursor.Y), ground);

    public double MetresPerPixelAt(Mm2 point) => projection.MetresPerPixelAt(WorldOf(point, null));

    public double? PixelsFromCursor(Mm2 point, int? heightTenthMm) =>
        projection.ToScreen(WorldOf(point, heightTenthMm)) is { } screen ? Vector2.Distance(screen, _cursor) : null;

    private Vector3 WorldOf(Mm2 point, int? heightTenthMm)
    {
        var (x, z) = (point.X / MillimetresPerMetre, point.Z / MillimetresPerMetre);
        return new Vector3(x, heightTenthMm is { } tenths ? tenths / TenthMillimetresPerMetre : terrainHeightM(x, z), z);
    }
}

/// <summary>
/// Where the camera stands and looks, and how it projects: when any of them changes, the pixels under a still cursor
/// change too.
/// </summary>
/// <param name="ViewHeightPx">The height of the view, in pixels.</param>
/// <param name="FieldOfViewDeg">The vertical field of view of the camera, in degrees.</param>
public readonly record struct MagnetCameraPose(Vector3 Position, Vector3 Forward, float ViewHeightPx, float FieldOfViewDeg);

/// <summary>What the marker of the magnet shows: the point it joins, its ring and the announcement (story 045).</summary>
/// <param name="RingRadiusM">The real radius of the magnet at <paramref name="Point"/>; null when nothing engages.</param>
public sealed record MagnetMark(Mm2 Point, double? RingRadiusM, MagnetAnnouncement? Announcement);

/// <summary>
/// Remembers the network of the last publication the valley takes through it, for the magnet (story 045); the network
/// is a shared snapshot, so it stays readable after its publication is given back.
/// </summary>
public sealed class RoadMagnetNetworkTap(ISimulationView view) : ISimulationView
{
    /// <summary>Null before the first publication with a network.</summary>
    public PublishedRoadNetwork? Network { get; private set; }

    public GameStatePublication GameState => view.GameState;

    public bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication)
    {
        if (!view.TryTakeNext(out publication))
        {
            return false;
        }

        var networks = publication.Shared<PublishedRoadNetwork>();
        Network = networks.IsEmpty ? Network : networks[^1];
        return true;
    }

    public void Release(StepPublication publication) => view.Release(publication);

    public void SetInterest(ViewInterest interest) => view.SetInterest(interest);
}

/// <summary>What the cursor of the magnet needs of the valley.</summary>
/// <param name="Network">The network of the last publication the view took; null before the first.</param>
/// <param name="GroundUnder">The point of the ground under the cursor, or null.</param>
/// <param name="Marks">The model of the drawing, whose ghost follows the resolved point (story 046b); none without it.</param>
public sealed record RoadMagnetCursorSetup(
    RoadMagnetParameters Parameters,
    ToolSelector Selector,
    ToolPlan Plan,
    Func<PublishedRoadNetwork?> Network,
    MagnetJoinRules Rules,
    ActionResolver Resolver,
    Func<ScreenPoint, Vector3?> GroundUnder,
    IMagnetCursorScreen Screen,
    PlanMarkModel? Marks = null);

/// <summary>
/// The magnet under the cursor of the roads tool (rule 11, story 045): asks for the resolved point only when the cursor,
/// the camera, the plan, the network or the state of the magnet change, and keeps what the marker shows. The actions
/// "toggle magnet" and "suspend magnet (hold)" are resolved here, with the profile of the active sub-tool.
/// </summary>
public sealed class RoadMagnetCursor
{
    /// <summary>The ids of behaviour of the draw context: which keys give them is data.</summary>
    public const string ToggleAction = "magnet_toggle";

    public const string SuspendAction = "magnet_suspend";

    // Universal: the plan and the magnet are in the millimetres of ADR-0016 D2.
    private const double MillimetresPerMetre = 1000;

    private readonly RoadMagnetCursorSetup _setup;
    private readonly RoadMagnet _magnet;
    private readonly Dictionary<string, KeyPress> _held = new(StringComparer.Ordinal);
    private FrameInputs? _asked;

    public RoadMagnetCursor(RoadMagnetCursorSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        _setup = setup;
        _magnet = new RoadMagnet(setup.Parameters, setup.Plan, setup.Network);
    }

    /// <summary>The option is on and "suspend magnet" is not held.</summary>
    public bool IsOn => Options.Magnet && !IsSuspended;

    /// <summary>What the marker shows; null for nothing.</summary>
    public MagnetMark? Shown { get; private set; }

    /// <summary>
    /// The point the click would place at the last frame, with its anchor, engaged or not (story 046b); null when the
    /// cursor is over no ground or the roads tool draws neither roads nor footbridges.
    /// </summary>
    public MagnetResult? Resolved { get; private set; }

    private ToolOptions Options => _setup.Selector.Options(ToolKind.Roads);

    private bool IsDrawing => _setup.Selector is
    { Active: ToolKind.Roads, ActiveSubTool: SubTool.Draw or SubTool.Footbridge };

    // Held keys are read with the profile of this moment, so a key held before the tool opened counts too.
    private bool IsSuspended
    {
        get
        {
            foreach (var press in _held.Values)
            {
                if (Resolves(press, InputGesture.Hold, SuspendAction))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>The ring of the magnet at a point: as far as it engages, in metres (rule 11, CA-H043-2).</summary>
    public static double RingRadiusM(RoadMagnetParameters parameters, double metresPerPixel)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var reach = Math.Min(parameters.SnapDistancePx * metresPerPixel, parameters.MaxSnapDistanceM);
        return Math.Max(reach, parameters.MinNodeSpacingMm / MillimetresPerMetre);
    }

    public void KeyChanged(KeyPress press, bool down)
    {
        if (!down)
        {
            _held.Remove(press.PhysicalKey);
            return;
        }

        // Alt is a state, not a modifier (camera and controls, rule 15): a held key counts whatever else is held,
        // as AltGr of some keyboards arrives with Ctrl.
        _held[press.PhysicalKey] = press with { Modifiers = KeyModifiers.None };
        if (Resolves(press, InputGesture.Press, ToggleAction))
        {
            Options.Magnet = !Options.Magnet;
        }
    }

    /// <summary>Every key is up: the window lost the focus.</summary>
    public void ReleaseAll() => _held.Clear();

    /// <summary>The resolved point of that instant, for the click.</summary>
    public MagnetResult ResolveAt(ScreenPoint cursor, Vector3 ground)
    {
        _setup.Screen.Aim(cursor, ground);
        return _magnet.Resolve(ground.X, ground.Z, _setup.Screen, IsOn);
    }

    /// <summary>Called every frame; it asks for the point only when something it or its ghost depends on changed.
    /// </summary>
    /// <param name="cursor">The cursor over the valley, or null when it is not over it.</param>
    /// <returns>True when <see cref="Shown"/> changed.</returns>
    public bool Frame(ScreenPoint? cursor, MagnetCameraPose camera)
    {
        var inputs = new FrameInputs(
            IsDrawing ? cursor : null, camera, _setup.Plan.Version, _setup.Plan.ArmedControl, _setup.Network(), IsOn);
        if (_asked == inputs)
        {
            return false;
        }

        _asked = inputs;
        Resolved = inputs.Cursor is { } point && _setup.GroundUnder(point) is { } ground ? ResolveAt(point, ground) : null;

        // Out of Draw and Footbridge there is no point, so no ghost of a click that places nothing (rule 11).
        _setup.Marks?.Follow(Resolved, inputs.Network);
        var shown = Resolved is { } result ? MarkOf(result, inputs.Network) : null;
        var changed = shown != Shown;
        Shown = shown;
        return changed;
    }

    // With an anchor, the ring and the announcement; too far to join, the announcement alone (story 044). The
    // announcement reads the plan of the ghost, which the evaluator will read (story 046b).
    private MagnetMark? MarkOf(MagnetResult result, PublishedRoadNetwork? network)
    {
        if (result.Target == MagnetTarget.None && !result.MustComeCloser)
        {
            return null;
        }

        var ghost = _setup.Marks?.Ghost;
        var announcement = TheClickCanJoin(result, ghost)
            ? MagnetAnnouncement.Of(result, _setup.Plan, network, _setup.Rules, ghost?.WithTheClick, ghost?.Added)
            : null;
        double? ring = result.MustComeCloser
            ? null
            : RingRadiusM(_setup.Parameters, _setup.Screen.MetresPerPixelAt(result.Point));
        return new MagnetMark(result.Point, ring, announcement);
    }

    // The announcement only promises what the click does (rule 11): nothing where it confirms or arms a control point,
    // and in curve mode only where its arcs end on the point (story 051c).
    private bool TheClickCanJoin(MagnetResult result, PlanGhost? ghost)
    {
        var plan = _setup.Plan;
        var isCurving = Options.Shape == PlanShape.Curve && plan.CurrentPlanStroke is { Footbridge: null };
        var armsAControl = isCurving && Options.Gesture == CurveGesture.ThreePoints;
        if (plan.ArmedControl is null && (result.OnLastPoint || armsAControl))
        {
            return false;
        }

        return !isCurving || result.MustComeCloser || ghost?.Added.Points[^1] == result.Point;
    }

    private bool Resolves(KeyPress press, InputGesture gesture, string action) =>
        _setup.Resolver.TryResolve(_setup.Selector.ActiveProfile, press, gesture, Unconditioned.Instance, out var resolved)
        && resolved == action;

    // What the resolved point and its ghost depend on; the network by reference, as each publication brings a new
    // one. Arming or dropping the gesture of a curve changes no version of the plan.
    private readonly record struct FrameInputs(
        ScreenPoint? Cursor, MagnetCameraPose Camera, int PlanVersion, Mm2? ArmedControl,
        PublishedRoadNetwork? Network, bool IsOn);
}
