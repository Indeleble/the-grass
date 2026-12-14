using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>The profile of a fixed grade (roads rule 4): a uniform ramp from each of its nodes to the next one.
/// </summary>
/// <param name="nodes">The height of each node and how far along the axis it is, from the start to the end.</param>
public sealed class FixedGradeProfile(IReadOnlyList<ProfileSample> nodes)
{
    // Unit conversion: a rise in millionths of a run in millimetres, in tenths of a millimetre.
    private const int PpmMmPerTenthMm = 100_000;

    public int HeightAt(long distanceMm)
    {
        var next = 1;
        while (next + 1 < nodes.Count && nodes[next].DistanceMm < distanceMm)
        {
            next++;
        }

        var (from, to) = (nodes[next - 1], nodes[next]);
        var run = to.DistanceMm - from.DistanceMm;
        var rise = (Int128)((long)to.HeightTenthMm - from.HeightTenthMm) * (distanceMm - from.DistanceMm);

        return run == 0 ? to.HeightTenthMm : Exact.ToGrid(from.HeightTenthMm + Exact.Rounded(rise, run));
    }

    /// <summary>The height closest to the wanted one that a ramp of this run reaches from another (F3).</summary>
    internal static int Limited(int fromTenthMm, int wantedTenthMm, long runMm, int maxRisePpm)
    {
        // Rounded down, so that the adjusted ramp is never above the limit.
        var reach = (long)((Int128)maxRisePpm * runMm / PpmMmPerTenthMm);

        return (int)Math.Clamp(wantedTenthMm, fromTenthMm - reach, fromTenthMm + reach);
    }

    /// <summary>The ramps steeper than the limit (F2).</summary>
    internal IEnumerable<ProfileFault> Faults(int maxRisePpm) => nodes.Zip(nodes.Skip(1))
        .Where(ramp => Math.Abs((long)ramp.Second.HeightTenthMm - ramp.First.HeightTenthMm) * PpmMmPerTenthMm
            > (Int128)maxRisePpm * (ramp.Second.DistanceMm - ramp.First.DistanceMm))
        .Select(ramp => new ProfileFault(
            RoadPlanReasons.SlopeTooSteep, ramp.First.DistanceMm, ramp.Second.DistanceMm));
}

/// <summary>A node of a plan section whose height is not the one the player asked for.</summary>
internal readonly record struct HeightAdjustment(int Section, int OriginalTenthMm, int AdjustedTenthMm);

/// <summary>
/// The heights of the nodes of a plan with fixed grades (roads rule 1): that of the network first, then the one
/// written, then that of the limit of the player, then the ground of the click. A node shared by two sections keeps
/// the height the first one drawn gives it. Pure.
/// </summary>
internal sealed class PlanNodeHeights
{
    private readonly Dictionary<(RoadStopKind, long, Mm2), int> _heights = [];
    private readonly List<HeightAdjustment> _adjustments = [];
    private readonly ImmutableArray<RoadPlanSection> _sections;
    private readonly ImmutableArray<RoadSectionTopology> _topology;
    private readonly RoadElevationRules _rules;
    private readonly GroundSurface _ground;

    /// <param name="imposed">The height the network gives a node of the plan.</param>
    public PlanNodeHeights(
        RoadPlan plan, ImmutableArray<RoadSectionTopology> topology, RoadElevationRules rules, GroundSurface ground,
        Func<RoadStop, int?> imposed)
    {
        _sections = plan.Sections;
        _topology = topology;
        _rules = rules;
        _ground = ground;
        var stops = topology.SelectMany(section => section.Stops).ToList();
        Fix(stops.Where(stop => stop.Kind != RoadStopKind.NewNode), imposed);
        Fix(stops.Where(stop => stop.Kind == RoadStopKind.NewNode), stop => stop.HeightTenthMm);
        for (var section = 0; section < _sections.Length; section++)
        {
            if (_sections[section].ProfileMode == RoadProfileMode.FixedGrade && topology[section].Axis.Length >= 2)
            {
                Resolve(section);
            }
        }
    }

    public IEnumerable<HeightAdjustment> AdjustmentsOf(int section) =>
        _adjustments.Where(adjustment => adjustment.Section == section);

    /// <summary>The height of a node of the plan or of the network, if any of them fixes it.</summary>
    public int? Of(RoadStop stop) => _heights.TryGetValue(stop.Identity, out var height) ? height : null;

    /// <summary>The ramps of a section of fixed grade, between the stops at those distances along its axis.</summary>
    public FixedGradeProfile ProfileOf(int section, IReadOnlyList<long> stopDistancesMm) => new(
        [.. _topology[section].Stops.Select((stop, i) => new ProfileSample(stopDistancesMm[i], _heights[stop.Identity]))]);

    private void Fix(IEnumerable<RoadStop> stops, Func<RoadStop, int?> heightOf)
    {
        foreach (var stop in stops)
        {
            if (heightOf(stop) is { } height)
            {
                _heights.TryAdd(stop.Identity, height);
            }
        }
    }

    // The nodes the player clicks are the ends; those in between that nothing fixes lie on the ramp.
    private void Resolve(int section)
    {
        var (stops, axis, vertices) = _topology[section];
        var lengths = TerrainFollowingProfile.LengthsOf(axis.AsSpan());
        var distances = vertices.Select(vertex => lengths[vertex]).ToArray();
        _heights.TryAdd(stops[0].Identity, ClickedGround(section, first: true));
        TakeEnd(section, stops[^1], Limited(section, distances));

        var known = Enumerable.Range(0, stops.Length).Where(i => _heights.ContainsKey(stops[i].Identity))
            .Select(i => new ProfileSample(distances[i], _heights[stops[i].Identity]))
            .ToArray();
        var ramps = new FixedGradeProfile(known);
        for (var i = 1; i + 1 < stops.Length; i++)
        {
            _heights.TryAdd(stops[i].Identity, ramps.HeightAt(distances[i]));
        }

        Note(section, first: true, stops[0]);
        Note(section, first: false, stops[^1]);
    }

    // The end of a deck gives way to the limit of the player even when its height is written (rule 9).
    private void TakeEnd(int section, RoadStop end, int height)
    {
        var yields = _sections[section] is { IsDeck: true, SlopeLimitPpm: not null } && end.Kind == RoadStopKind.NewNode;
        if (yields || !_heights.ContainsKey(end.Identity))
        {
            _heights[end.Identity] = height;
        }
    }

    // The height of the second node: the ground of the click, within the limit of the player and of the type from
    // the last node before it that has one.
    private int Limited(int section, long[] distances)
    {
        var wanted = Click(section, first: false).HeightTenthMm ?? ClickedGround(section, first: false);
        if (_sections[section].SlopeLimitPpm is not { } limit)
        {
            return wanted;
        }

        var stops = _topology[section].Stops;
        var from = Enumerable.Range(0, stops.Length - 1).Last(i => _heights.ContainsKey(stops[i].Identity));
        var maxRise = Math.Min(limit, _rules.MaxRisePpmByType[_sections[section].TypeId]);

        return FixedGradeProfile.Limited(
            _heights[stops[from].Identity], wanted, distances[^1] - distances[from], maxRise);
    }

    private StrokePoint Click(int section, bool first)
    {
        var points = _sections[section].Stroke.Points;

        return first ? points[0] : points[^1];
    }

    private int ClickedGround(int section, bool first) => Exact.ToGrid(
        Exact.Rounded(_ground.FineAt(Click(section, first).Position), GroundSurface.FinePerTenthMm));

    private void Note(int section, bool first, RoadStop stop)
    {
        var original = Click(section, first).HeightTenthMm ?? ClickedGround(section, first);
        var adjusted = _heights[stop.Identity];
        if (original != adjusted)
        {
            _adjustments.Add(new(section, original, adjusted));
        }
    }
}
