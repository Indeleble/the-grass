using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Simulation.Roads;

/// <summary>What a profile takes at a distance along its axis.</summary>
/// <param name="Height">Null where nothing imposes one.</param>
/// <param name="DeckRisePpm">Set for an end of a deck: the slope of the ramp the profile leaves it with.</param>
internal readonly record struct ImposedHeight(long At, int? Height, int? DeckRisePpm);

/// <summary>The surface of a section along its axis.</summary>
/// <param name="HeightAt">Its height at a distance.</param>
/// <param name="DeckRamps">The ramps it leaves the decks at its ends with.</param>
internal readonly record struct SectionHeights(Func<long, int> HeightAt, IReadOnlyList<DeckRamp> DeckRamps)
{
    /// <summary>How far along the axis its ends on a deck are.</summary>
    public IReadOnlyList<long> DeckEnds { get; init; } = [];
}

/// <summary>The heights of a resolved plan against the ground (roads rules 1, 3 and 4). Pure.</summary>
internal sealed class RoadPlanElevation
{
    // Rule 3: the profile is sampled every quarter of the node spacing.
    private const int SamplesPerSpacing = 4;

    private readonly IRoadNetworkReader _roads;
    private readonly IRoadRulesReader _rules;
    private readonly GroundSurface _ground;
    private readonly RoadPlan _plan;
    private readonly PlanNodeHeights _nodes;

    // Only looked up, never walked.
    private readonly HashSet<(RoadStopKind, long, Mm2)> _plannedDeckEnds;
    private readonly ImmutableArray<RoadSectionTopology> _topology;
    private readonly int[] _plannedDecks;

    public RoadPlanElevation(
        RoadPlan plan, ImmutableArray<RoadSectionTopology> topology, IRoadNetworkReader roads,
        IRoadRulesReader rules, GroundSurface ground)
    {
        _roads = roads;
        _rules = rules;
        _ground = ground;
        _nodes = new PlanNodeHeights(plan, topology, _rules.Elevation, ground, ImposedByTheNetwork);
        _topology = topology;
        _plan = plan;
        _plannedDecks = [.. Enumerable.Range(0, topology.Length).Where(i => plan.Sections[i].IsDeck)];
        _plannedDeckEnds =
        [
            .. _plannedDecks.SelectMany(i => new[] { topology[i].Stops[0].Identity, topology[i].Stops[^1].Identity }),
        ];
    }

    private static int SpacingOf(IRoadRulesReader rules) => Math.Max(1, rules.MinNodeSpacingMm / SamplesPerSpacing);

    /// <summary>The step a profile is sampled at, at the longest.</summary>
    public int SpacingMm => SpacingOf(_rules);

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
        IEnumerable<ProfileFault> NotReused(IEnumerable<ProfileFault> faults) => faults.Where(fault =>
            !Enumerable.Range(0, reused.Count)
                .Any(i => reused[i] && fault.FromMm >= stops[i] && fault.ToMm <= stops[i + 1]));
        if (section.ProfileMode == RoadProfileMode.FixedGrade)
        {
            // The earthworks take the difference with the ground (rule 4).
            return NotReused(_nodes.ProfileOf(index, stops).Faults(maxRise));
        }

        var profile = FollowingProfileOf(topology, stops, maxRise);
        var limits = new ProfileLimits(section.WidthMm, maxRise, _rules.Elevation.MaxTerrainAdjustmentMm);

        var faults = NotReused(profile.Faults(_ground, limits, SpacingMm)).ToList();

        return NamingShortAccess(faults, topology, profile, maxRise);
    }

    // Rule 9: the last step of a ramp that rides to the free end of its road, and is still off the ground there, is
    // not a slope of the road: it is too short. The fault then gives two lengths, not where it is.
    private IEnumerable<ProfileFault> NamingShortAccess(
        List<ProfileFault> faults, RoadSectionTopology topology, TerrainFollowingProfile profile, int maxRisePpm)
    {
        if (FreeEndedAccessOf(topology) is not { } access)
        {
            return faults;
        }

        var length = TerrainFollowingProfile.LengthsOf(topology.Axis.AsSpan())[^1];
        bool IsLastStep(ProfileFault fault) => fault.Code == RoadPlanReasons.SlopeTooSteep
            && (access.IsDeckFirst ? fault.ToMm == length : fault.FromMm == 0);

        // A ramp that reaches the ground before the end does not cover the whole road.
        if (profile.DeckRamps() is not [var ramp] || ramp != new DeckRamp(0, length) || !faults.Any(IsLastStep))
        {
            return faults;
        }

        var needed = LengthNeededBy(access, length, maxRisePpm);

        return faults.Where(fault => !IsLastStep(fault))
            .Append(new(RoadPlanReasons.AccessTooShort, length, needed));
    }

    // A road off one deck whose other stops take any height: nothing but its length stops its ramp. [PREGUNTA:
    // aplicada la recomendada] One that ends at a node or crosses a road before the ground keeps slope_too_steep.
    private FreeEndedAccess? FreeEndedAccessOf(RoadSectionTopology topology)
    {
        var isDeckFirst = IsDeckEnd(topology.Stops[0]);
        var deck = isDeckFirst ? 0 : topology.Stops.Length - 1;
        if (!IsDeckEnd(topology.Stops[deck])
            || topology.Stops.Where((_, i) => i != deck).Any(stop => IsDeckEnd(stop) || HeightOf(stop) is not null)
            || HeightOf(topology.Stops[deck]) is not { } height)
        {
            return null;
        }

        var (first, last) = (topology.Axis[0], topology.Axis[^1]);

        return isDeckFirst ? new(true, first, last, height) : new(false, last, first, height);
    }

    // [PREGUNTA: aplicada la recomendada] Past the free end the ground is taken to go on as it does from the deck to
    // it, on a straight line. Zero when the ramp gets no nearer to it.
    private long LengthNeededBy(FreeEndedAccess access, long length, int maxRisePpm)
    {
        var deck = (long)access.DeckHeight * GroundSurface.FinePerTenthMm;
        var (under, ahead) = (_ground.FineAt(access.Deck), _ground.FineAt(access.Free));
        var side = Math.Sign(deck - ahead);
        var gap = side * (deck - under);
        var fall = (long)((Int128)maxRisePpm * GroundSurface.FineOfMm(length) / 1_000_000);
        var closed = fall + (side * (ahead - under));
        if (closed <= 0)
        {
            return 0;
        }

        // Rounded up; a ground falling all but as fast as the ramp asks for more than a parameter holds.
        var needed = (((Int128)length * gap) + closed - 1) / closed;

        return (long)Int128.Min(needed, int.MaxValue);
    }

    /// <summary>The steepest rise of a section: that of its type, or the one the player set if lower.</summary>
    public int MaxRiseOf(RoadPlanSection section)
    {
        var maxRise = _rules.Elevation.MaxRisePpmByType[section.TypeId];

        return Math.Min(maxRise, section.SlopeLimitPpm ?? maxRise);
    }

    /// <summary>The height of the surface of a section at each distance along its axis.</summary>
    public Func<long, int> HeightsAlong(int index, RoadPlanSection section, RoadSectionTopology topology) =>
        ProfileAlong(index, section, topology).HeightAt;

    /// <summary>The same, with the ramps the section leaves the decks at its ends with.</summary>
    public SectionHeights ProfileAlong(int index, RoadPlanSection section, RoadSectionTopology topology)
    {
        var stops = StopDistancesOf(topology);

        if (section.ProfileMode == RoadProfileMode.FixedGrade)
        {
            return new(_nodes.ProfileOf(index, stops).HeightAt, []);
        }

        var profile = FollowingProfileOf(topology, stops, MaxRiseOf(section));

        return new(profile.HeightAt, profile.DeckRamps())
        {
            DeckEnds = [.. new[] { 0, stops.Length - 1 }.Where(i => IsDeckEnd(topology.Stops[i])).Select(i => stops[i])],
        };
    }

    /// <summary>The decks of the plan and of the network that end at a stop.</summary>
    public IEnumerable<DeckEnd> DecksAt(RoadStop stop) => PlannedDecksAt(stop).Concat(NetworkDecksAt(stop));

    private IEnumerable<DeckEnd> PlannedDecksAt(RoadStop stop)
    {
        foreach (var i in _plannedDecks)
        {
            var (first, last) = (_topology[i].Stops[0].Identity, _topology[i].Stops[^1].Identity);
            if (first == stop.Identity || last == stop.Identity)
            {
                var stops = StopDistancesOf(_topology[i]);
                var heightAt = _nodes.ProfileOf(i, stops).HeightAt;
                yield return EndOfDeck(
                    _topology[i].Axis.AsMemory(), heightAt(0), heightAt(stops[^1]), _plan.Sections[i].WidthMm,
                    first == stop.Identity);
            }
        }
    }

    private IEnumerable<DeckEnd> NetworkDecksAt(RoadStop stop)
    {
        if (stop.Kind != RoadStopKind.ExistingNode || _rules.Footbridge is not { } footbridge)
        {
            return [];
        }

        var node = new RoadNodeId(stop.EntityId);

        return RoadTerraformingRequest.SectionsEndingAt(_roads, node)
            .Where(road => road.TypeId == footbridge.TypeId)
            .Select(road => EndOfDeck(
                _roads.Axis(road.Id), _roads.Node(road.Start).HeightTenthMm, _roads.Node(road.End).HeightTenthMm,
                road.WidthMm, road.Start == node));
    }

    private static DeckEnd EndOfDeck(
        ReadOnlyMemory<Mm2> axis, int startHeight, int endHeight, int widthMm, bool isStart)
    {
        if (isStart)
        {
            return new(axis, startHeight, endHeight, widthMm);
        }

        var backwards = axis.ToArray();
        Array.Reverse(backwards);

        return new(backwards, endHeight, startHeight, widthMm);
    }

    private static long[] StopDistancesOf(RoadSectionTopology topology)
    {
        var lengths = TerrainFollowingProfile.LengthsOf(topology.Axis.AsSpan());

        return [.. topology.StopVertices.Select(vertex => lengths[vertex])];
    }

    private TerrainFollowingProfile FollowingProfileOf(RoadSectionTopology topology, long[] stops, int maxRisePpm)
    {
        var last = topology.Stops.Length - 1;

        return Profile(_ground, _rules, topology.Axis.AsSpan(), topology.Stops.Select((stop, i) => new ImposedHeight(
            stops[i], HeightOf(stop), (i == 0 || i == last) && IsDeckEnd(stop) ? maxRisePpm : null)));
    }

    // Of a footbridge of the plan or of one already in the network.
    private bool IsDeckEnd(RoadStop stop) => _plannedDeckEnds.Contains(stop.Identity)
        || (stop.Kind == RoadStopKind.ExistingNode && IsDeckNode(_roads, _rules, new(stop.EntityId)));

    private static bool IsDeckNode(IRoadNetworkReader roads, IRoadRulesReader rules, RoadNodeId node) =>
        rules.Footbridge is { } footbridge
        && RoadTerraformingRequest.SectionsEndingAt(roads, node).Any(road => road.TypeId == footbridge.TypeId);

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
        var maxRise = rules.Elevation.MaxRisePpmByType[existing.TypeId];
        ImposedHeight At(long distance, RoadNodeId node) => new(
            distance, roads.Node(node).HeightTenthMm, IsDeckNode(roads, rules, node) ? maxRise : null);
        var profile = Profile(ground, rules, axis.Span, [At(0, existing.Start), At(length, existing.End)]);

        return profile.HeightAt(RoadPlanTopology.ClosestOn(axis, at).LengthAlongMm);
    }

    private static TerrainFollowingProfile Profile(
        GroundSurface ground, IRoadRulesReader rules, ReadOnlySpan<Mm2> axis, IEnumerable<ImposedHeight> imposed)
    {
        var profile = TerrainFollowingProfile.Of(
            ground, axis, SpacingOf(rules), rules.Elevation.SmoothingLengthMm);
        var known = imposed.Where(at => at.Height is not null).ToList();
        ProfilePin PinOf(ImposedHeight at) => new(at.At, at.Height!.Value);
        ProfilePin[] pins = [.. known.Where(at => at.DeckRisePpm is null).Select(PinOf)];
        profile.Pin(pins, rules.Elevation.JunctionRampMm);
        var decks = known.Where(at => at.DeckRisePpm is not null).ToList();
        if (decks.Count > 0)
        {
            // Both ends are of one section, whose ramps have one slope.
            profile.LeaveDecks([.. decks.Select(PinOf)], pins, decks[0].DeckRisePpm!.Value);
        }

        return profile;
    }

    private readonly record struct FreeEndedAccess(bool IsDeckFirst, Mm2 Deck, Mm2 Free, int DeckHeight);

    // Only the plane of the platform is read here, which the profiles of the branches do not change.
    private sealed class LevelBranches : IBranchProfile
    {
        public int HeightAt(long segmentId, long distanceMm) => 0;
    }
}
