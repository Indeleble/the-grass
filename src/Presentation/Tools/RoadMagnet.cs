using System;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// The parameters of the magnet: the values of the drawing tools data (story 042) and the node spacing of the roads
/// data. Presentation does not reference the content, so whoever builds the tool copies them here (story 045).
/// </summary>
/// <param name="SnapDistancePx">`snap_distance_px`.</param>
/// <param name="MaxSnapDistanceM">`max_snap_distance_m`.</param>
/// <param name="MaxLayoutMPerPx">`max_layout_m_per_px`.</param>
/// <param name="MinNodeSpacingMm">`min_node_spacing_m`, in millimetres as the plan takes it.</param>
public sealed record RoadMagnetParameters(
    double SnapDistancePx, double MaxSnapDistanceM, double MaxLayoutMPerPx, int MinNodeSpacingMm);

/// <summary>How the frame sees the ground, through the projection of the camera (camera and controls, rule 10).</summary>
public interface IMagnetScreen
{
    /// <summary>How many metres a pixel covers at the point under the cursor (F3).</summary>
    double MetresPerPixelAtCursor { get; }

    /// <summary>The distance on screen from the cursor to a point of the ground at its height.</summary>
    /// <param name="heightTenthMm">The height of the point, or null for the terrain under it.</param>
    /// <returns>Null when the point is not in front of the camera.</returns>
    double? PixelsFromCursor(Mm2 point, int? heightTenthMm);
}

/// <summary>What the magnet stuck the cursor to.</summary>
public enum MagnetTarget
{
    None,
    Node,
    Section,
    PlanPoint,
    PlanSpan,
}

/// <summary>The resolved point of the cursor and what it is attached to (ADR-0016 D10).</summary>
/// <param name="Point">The resolved point, rounded to the millimetre once.</param>
/// <param name="Anchor">The existing node or section the point joins; none for the ground and for the plan.</param>
public readonly record struct MagnetResult(Mm2 Point, Anchor Anchor, MagnetTarget Target)
{
    /// <summary>The finished stroke of the plan the point is on; null for the network and the stroke in progress.</summary>
    public PlanStroke? Stroke { get; init; }

    /// <summary>The point of <see cref="Stroke"/> the result is, or -1 when it is on one of its spans.</summary>
    public int PointIndex { get; init; }

    /// <summary>A candidate was within reach but a pixel covers too much ground to join: "come closer to join".</summary>
    public bool MustComeCloser { get; init; }
}

/// <summary>
/// The magnet to nodes and sections of the roads tool (rule 11): sticks the point of the ground to the node or the
/// section near it, of the network or of the plan itself.
/// </summary>
public sealed class RoadMagnet
{
    /// <param name="network">The network of the last publication the view took; null before the first.</param>
    public RoadMagnet(RoadMagnetParameters parameters, ToolPlan plan, Func<PublishedRoadNetwork?> network)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(network);
    }

    /// <param name="isOn">The option is on and "suspend magnet" is not held.</param>
    public MagnetResult Resolve(double xMetres, double zMetres, IMagnetScreen screen, bool isOn) =>
        throw new NotImplementedException();
}
