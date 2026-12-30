using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>The heights of a resolved plan against the ground (roads rules 1, 3 and 4). Pure.</summary>
internal sealed class RoadPlanElevation
{
    // Rule 3: the profile is sampled every quarter of the node spacing.
    private const int SamplesPerSpacing = 4;

    private readonly IRoadNetworkReader _roads;
    private readonly IRoadRulesReader _rules;
    private readonly GroundSurface _ground;
    private readonly PlanNodeHeights _nodes;

    public RoadPlanElevation(
        RoadPlan plan, ImmutableArray<RoadSectionTopology> topology, IRoadNetworkReader roads,
        IRoadRulesReader rules, GroundSurface ground)
    {
        _roads = roads;
        _rules = rules;
        _ground = ground;
        _nodes = new PlanNodeHeights(plan, topology, _rules.Elevation, ground, ImposedByTheNetwork);
    }

    private static int SpacingOf(IRoadRulesReader rules) => Math.Max(1, rules.MinNodeSpacingMm / SamplesPerSpacing);

    private int SpacingMm => SpacingOf(_rules);

    public IEnumerable<HeightAdjustment> AdjustmentsOf(int section) => _nodes.AdjustmentsOf(section);

    /// <summary>The faults of a section, leaving out those within the stretches that reuse a road.</summary>
    public IEnumerable<ProfileFault> FaultsOf(
        int index, RoadPlanSection section, RoadSectionTopology topology, IReadOnlyList<bool> reused)
    {
        // A section with both ends on one node has no piece to reject it, and would be confirmed and not built.
        // The 1 is not millimetres: it is the parameter Ring gives to min_ring, the nodes of the ring.
        if (topology.Axis.Length < 2)
        {
            return [new(RoadPlanReasons.MinRing, 1, 0)];
        }

        var stops = StopDistancesOf(topology);
        var maxRise = MaxRiseOf(section);
        IEnumerable<ProfileFault> faults;
        if (section.ProfileMode == RoadProfileMode.FixedGrade)
        {
            // The earthworks take the difference with the ground (rule 4).
            faults = _nodes.ProfileOf(index, stops).Faults(maxRise);
        }
        else
        {
            var profile = FollowingProfileOf(topology, stops);
            var limits = new ProfileLimits(section.WidthMm, maxRise, _rules.Elevation.MaxTerrainAdjustmentMm);
            faults = profile.Faults(_ground, limits, SpacingMm);
        }

        return faults.Where(fault => !Enumerable.Range(0, reused.Count)
            .Any(i => reused[i] && fault.FromMm >= stops[i] && fault.ToMm <= stops[i + 1]));
    }

    /// <summary>The steepest rise of a section: that of its type, or the one the player set if lower.</summary>
    public int MaxRiseOf(RoadPlanSection section)
    {
        var maxRise = _rules.Elevation.MaxRisePpmByType[section.TypeId];

        return Math.Min(maxRise, section.SlopeLimitPpm ?? maxRise);
    }

    /// <summary>The height of the surface of a section at each distance along its axis.</summary>
    public Func<long, int> HeightsAlong(int index, RoadPlanSection section, RoadSectionTopology topology)
    {
        var stops = StopDistancesOf(topology);

        return section.ProfileMode == RoadProfileMode.FixedGrade
            ? _nodes.ProfileOf(index, stops).HeightAt
            : FollowingProfileOf(topology, stops).HeightAt;
    }

    private static long[] StopDistancesOf(RoadSectionTopology topology)
    {
        var lengths = TerrainFollowingProfile.LengthsOf(topology.Axis.AsSpan());

        return [.. topology.StopVertices.Select(vertex => lengths[vertex])];
    }

    private TerrainFollowingProfile FollowingProfileOf(RoadSectionTopology topology, long[] stops) =>
        Profile(topology.Axis.AsSpan(), topology.Stops.Select((stop, i) => (stops[i], HeightOf(stop))));

    /// <summary>
    /// The platform of a junction, if the node is one, whether it leaves the ground by more than the adjustment
    /// and where it ends on each branch. It is the inclined plane of rule 1: the slope of the ground at the node,
    /// no steeper than the given one.
    /// </summary>
    public (JunctionPlatform Published, bool IsApart, ImmutableArray<JunctionCut> Cuts)? PlatformOf(
        CompoundJunction junction, RoadStop node, int maxRisePpm)
    {
        // A node of fewer branches is a bend or the end of a road, not a junction.
        if (junction.BranchCount < CompoundJunction.FewestBranchesOfAJunction || junction.Pieces is not { } pieces)
        {
            return null;
        }

        var site = new JunctionSite(node.Position, _ground.AtNode(node.Position), HeightOf(node));
        var platform = JunctionElevation
            .Of(pieces, site, new(_rules.Elevation.JunctionRampMm, maxRisePpm), new LevelBranches())
            .Platform;
        var allowed = GroundSurface.FineOfMm(_rules.Elevation.MaxTerrainAdjustmentMm);

        var flats = pieces.Pieces.ToArray().Where(piece => piece.Kind == JunctionPieceKind.Platform).ToList();
        var isApart = flats
            .SelectMany(piece => GroundSurface.Extremes(pieces.Vertices, piece.Contour))
            .Any(point => Math.Abs(((long)platform.HeightAt(point) * GroundSurface.FinePerTenthMm) - _ground.FineAt(point))
                > allowed);
        var polygons = flats.Select(piece => piece.Contour.ToArray().Select(i => pieces.Vertices[i]).ToArray()).ToArray();
        var shape = _ground.Shape;
        var runs = PathFootprint.Cells(polygons, [], shape.WidthCells, shape.HeightCells);
        var cells = RoadPlanSurface.CellsOf(runs, shape).Select(cell => cell.Index);

        var cuts = pieces.Branches.ToArray()
            .Select(branch => new JunctionCut(branch.Axis.SegmentId, branch.Axis.Node, branch.Cut));

        return (new([.. cells], platform, maxRisePpm), isApart, [.. cuts]);
    }

    /// <summary>The height a stop imposes, if it does: that of the network or that of a fixed grade of the plan.
    /// </summary>
    public int? HeightOf(RoadStop stop) => _nodes.Of(stop) ?? stop.HeightTenthMm;

    // A node of the network, or a junction on a road, whose profile gives the height.
    private int? ImposedByTheNetwork(RoadStop stop)
    {
        if (stop.Kind != RoadStopKind.OnSection)
        {
            return stop.HeightTenthMm;
        }

        return HeightOnSection(_roads, _rules, _ground, new RoadSectionId(stop.EntityId), stop.Position)
            ?? stop.HeightTenthMm;
    }

    /// <summary>The height of the profile of a section that follows the terrain at the point of its axis closest
    /// to the given one; null on a fixed grade, whose height is the linear one between its nodes.</summary>
    internal static int? HeightOnSection(
        IRoadNetworkReader roads, IRoadRulesReader rules, GroundSurface ground, RoadSectionId id, Mm2 at)
    {
        var existing = roads.Section(id);
        if (existing.ProfileMode != RoadProfileMode.FollowTerrain)
        {
            return null;
        }

        var axis = roads.Axis(id);
        var length = TerrainFollowingProfile.LengthsOf(axis.Span)[^1];
        var profile = Profile(
            ground, rules, axis.Span,
            [(0L, roads.Node(existing.Start).HeightTenthMm), (length, roads.Node(existing.End).HeightTenthMm)]);

        return profile.HeightAt(RoadPlanTopology.ClosestOn(axis, at).LengthAlongMm);
    }

    private TerrainFollowingProfile Profile(ReadOnlySpan<Mm2> axis, IEnumerable<(long At, int? Height)> imposed) =>
        Profile(_ground, _rules, axis, imposed);

    private static TerrainFollowingProfile Profile(
        GroundSurface ground, IRoadRulesReader rules, ReadOnlySpan<Mm2> axis, IEnumerable<(long At, int? Height)> imposed)
    {
        var profile = TerrainFollowingProfile.Of(
            ground, axis, SpacingOf(rules), rules.Elevation.SmoothingLengthMm);
        var pins = imposed.Where(pin => pin.Height is not null).Select(pin => new ProfilePin(pin.At, pin.Height!.Value));
        profile.Pin([.. pins], rules.Elevation.JunctionRampMm);

        return profile;
    }

    // Only the plane of the platform is read here, which the profiles of the branches do not change.
    private sealed class LevelBranches : IBranchProfile
    {
        public int HeightAt(long segmentId, long distanceMm) => 0;
    }
}
