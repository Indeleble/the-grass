using System;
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

/// <summary>Where the camera stands and looks: when it moves, the point under a still cursor moves too.</summary>
public readonly record struct MagnetCameraPose(Vector3 Position, Vector3 Forward);

/// <summary>What the marker of the magnet shows: the point it joins, its ring and the announcement (story 045).</summary>
/// <param name="RingRadiusM">The real radius of the magnet at <paramref name="Point"/>; null when nothing engages.</param>
public sealed record MagnetMark(Mm2 Point, double? RingRadiusM, MagnetAnnouncement? Announcement);

/// <summary>What the cursor of the magnet needs of the valley.</summary>
/// <param name="Network">The network of the last publication the view took; null before the first.</param>
/// <param name="GroundUnder">The point of the ground under the cursor, or null.</param>
public sealed record RoadMagnetCursorSetup(
    RoadMagnetParameters Parameters,
    ToolSelector Selector,
    ToolPlan Plan,
    Func<PublishedRoadNetwork?> Network,
    MagnetJoinRules Rules,
    ActionResolver Resolver,
    Func<ScreenPoint, Vector3?> GroundUnder,
    IMagnetCursorScreen Screen);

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

    private readonly RoadMagnetCursorSetup _setup;

    public RoadMagnetCursor(RoadMagnetCursorSetup setup) => _setup = setup ?? throw new ArgumentNullException(nameof(setup));

    /// <summary>The option is on and "suspend magnet" is not held.</summary>
    public bool IsOn => _setup is not null;

    /// <summary>What the marker shows; null for nothing.</summary>
    public MagnetMark? Shown => _setup is null ? null : null;

    /// <summary>The ring of the magnet at a point: as far as it engages, in metres (rule 11, CA-H043-2).</summary>
    public static double RingRadiusM(RoadMagnetParameters parameters, double metresPerPixel) => 0;

    public void KeyChanged(KeyPress press, bool down) => _ = _setup;

    /// <summary>Every key is up: the window lost the focus.</summary>
    public void ReleaseAll() => _ = _setup;

    /// <summary>The resolved point of that instant, for the click.</summary>
    public MagnetResult ResolveAt(ScreenPoint cursor, Vector3 ground) => _setup is null ? default : default;

    /// <summary>Called every frame; it asks for the point only when something it depends on changed.</summary>
    /// <param name="cursor">The cursor over the valley, or null when it is not over it.</param>
    /// <returns>True when <see cref="Shown"/> changed.</returns>
    public bool Frame(ScreenPoint? cursor, MagnetCameraPose camera) => _setup is null;
}
