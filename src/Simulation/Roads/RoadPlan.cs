using System;
using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Simulation.Roads;

/// <summary>A section the player draws: its canonical stroke, from node to node, its width and its road type.
/// </summary>
/// <param name="SlopeLimitPpm">The steepest rise the player set in the tool, in millionths, if any.</param>
public readonly record struct RoadPlanSection(
    Stroke Stroke,
    int WidthMm,
    int TypeId = 0,
    RoadProfileMode ProfileMode = RoadProfileMode.FollowTerrain,
    int? SlopeLimitPpm = null)
{
    // Set by the evaluator, never by who draws the plan: a footbridge deck (roads rule 9).
    internal bool IsDeck { get; init; }

    // Set by the commands that lay a road of the network again where it was: what a road already there may be, it still may.
    internal bool IsOfTheNetwork { get; init; }

    // Worked out again each time from the geometry of the plan, never by who draws it: what may go under the minimum radius
    // because two kinks have no room between them (rule 11 of the tool).
    internal TightMarks Tight { get; init; }
}

/// <summary>The parameters of the heights of a road, in integer millimetres and millionths.</summary>
/// <param name="SmoothingLengthMm">`smoothing_length_m`.</param>
/// <param name="MaxTerrainAdjustmentMm">`max_terrain_adjustment_m`: the largest cut or fill.</param>
/// <param name="JunctionRampMm">`junction_ramp_m`.</param>
/// <param name="MaxRisePpmByType">`max_slope_deg` of each road type as a rise over a run, by type id.</param>
public sealed record RoadElevationRules(
    int SmoothingLengthMm, int MaxTerrainAdjustmentMm, int JunctionRampMm, ImmutableArray<int> MaxRisePpmByType);

/// <summary>The geometric limits of a road type, in millimetres.</summary>
/// <param name="MinCurveRadiusMm">`min_curve_radius_m`.</param>
/// <param name="MinWidthMm">`min_width_m`.</param>
/// <param name="MaxWidthMm">`max_width_m`.</param>
/// <param name="IsFootbridge">`footbridge`: its sections are decks, which only <see cref="RoadFootbridgeRules"/> can
/// judge.</param>
public readonly record struct RoadTypeLimits(
    int MinCurveRadiusMm, int MinWidthMm, int MaxWidthMm, bool IsFootbridge = false);

/// <summary>What a roads plan carries before it is evaluated (ADR-0016 D3): its sections, in drawing order.</summary>
public sealed record RoadPlan(ImmutableArray<RoadPlanSection> Sections)
{
    /// <summary>The road of each section, for a plan that lays those of the network again; none if they are of a road yet
    /// to be.</summary>
    internal ImmutableArray<RoadGroupId> Groups { get; init; } = [];

    internal RoadGroupId GroupOf(int section) => Groups.IsEmpty ? RoadWorkOrders.PlannedGroup : Groups[section];
}

/// <summary>The parameters of data/ the roads evaluator reads, already in integer millimetres.</summary>
public interface IRoadRulesReader
{
    /// <summary>`separacion_nodos_min_m` of the roads specification: two nodes may be exactly this far apart.</summary>
    int MinNodeSpacingMm { get; }

    /// <summary>The widest road any type allows, which bounds how far away a road can still touch another.</summary>
    int MaxRoadWidthMm { get; }

    /// <summary>The corners of a junction (data/logistics/roads/junctions.jsonc).</summary>
    JunctionShape JunctionShape { get; }

    /// <summary>Angles, branches and fusion distance of a junction, with the node spacing.</summary>
    JunctionLimits JunctionLimits { get; }

    /// <summary>What a section that follows the terrain is checked against.</summary>
    RoadElevationRules Elevation { get; }

    /// <summary>The limits of each road type, by type id.</summary>
    ImmutableArray<RoadTypeLimits> Types { get; }

    /// <summary>`build_hours_per_m2` of each road type, by type id.</summary>
    ImmutableArray<Duration> SurfaceWorkPerM2 { get; }

    /// <summary>
    /// The limits a straight stroke of that type is rounded with (ADR-0016 D3): the only place they are built, so the
    /// tool colours what the evaluator checks and the command builds (ADR-0017 D9).
    /// </summary>
    StraightStrokeLimits StrokeLimitsOf(int typeId) =>
        new(new CurveLimits(Types[typeId].MinCurveRadiusMm, JunctionShape.ToleranceMm), JunctionLimits);

    /// <summary>The footbridges, if the game has them.</summary>
    RoadFootbridgeRules? Footbridge => null;

    /// <summary>What the water of a site is compared with; without it a plan says nothing of the water.</summary>
    RoadWadingRule? Wading => null;
}

/// <summary>The rules as loaded from data/.</summary>
public sealed class RoadPlanRules : IRoadRulesReader
{
    /// <exception cref="ArgumentOutOfRangeException">A distance that is not positive.</exception>
    /// <exception cref="ArgumentNullException">Limits without their fusion distance.</exception>
    public RoadPlanRules(
        int maxRoadWidthMm, JunctionShape junctionShape, JunctionLimits junctionLimits, RoadElevationRules elevation,
        ImmutableArray<RoadTypeLimits> types, ImmutableArray<Duration> surfaceWorkPerM2)
    {
        ArgumentNullException.ThrowIfNull(elevation);
        SurfaceWorkPerM2 = surfaceWorkPerM2;
        Types = types;
        Elevation = elevation;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(junctionLimits.MinNodeSpacingMm);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxRoadWidthMm);
        ArgumentNullException.ThrowIfNull(junctionLimits.MinDistance);
        MaxRoadWidthMm = maxRoadWidthMm;
        JunctionShape = junctionShape;
        JunctionLimits = junctionLimits;
    }

    public int MinNodeSpacingMm => JunctionLimits.MinNodeSpacingMm;

    public int MaxRoadWidthMm { get; }

    public JunctionShape JunctionShape { get; }

    public JunctionLimits JunctionLimits { get; }

    public RoadElevationRules Elevation { get; }

    public ImmutableArray<RoadTypeLimits> Types { get; }

    public ImmutableArray<Duration> SurfaceWorkPerM2 { get; }

    public RoadFootbridgeRules? Footbridge { get; init; }

    public RoadWadingRule? Wading { get; init; }
}
