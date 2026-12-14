using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>The footbridge of data/ (roads rule 9). It is a road type: its deck takes the slope, the width and
/// the radius of that type.</summary>
/// <param name="TypeId">The road type whose sections are footbridges.</param>
/// <param name="MaxPierHeightMm">`max_pier_height_m`.</param>
/// <param name="Rates">The work and wood of its deck and pillars (F5).</param>
public sealed record RoadFootbridgeRules(int TypeId, int MaxPierHeightMm, RoadWorkRates Rates);

/// <summary>What the evaluator says of footbridges besides what it says of any section.</summary>
public static class FootbridgePlan
{
    /// <summary>The id of the cost in wood of a roads plan, in cubic centimetres.</summary>
    public const string WoodCost = "road_wood";

    /// <summary>Not buildable: a road joins a footbridge on its deck. Parameter: the footbridge section id, or
    /// zero for one of the plan.</summary>
    public const string JunctionOnDeck = "junction_on_crossing";

    /// <summary>Not buildable: a pillar taller than the maximum. Parameters: its height and the maximum, in mm.
    /// </summary>
    public const string PillarTooTall = "pillar_height";

    /// <summary>Note: water under a footbridge of the plan today. Parameters: the section of the plan and its
    /// depth in mm.</summary>
    public const string WaterDepthNote = "water_depth";

    // A deck is a ramp between its two ends, and the second one gives way to the limit of the player (rule 9).
    internal static RoadPlan Normalised(RoadPlan plan, IRoadRulesReader rules) =>
        new([.. plan.Sections.Select(section => section.TypeId == rules.Footbridge?.TypeId
            ? section with { ProfileMode = RoadProfileMode.FixedGrade, IsDeck = true }
            : section)]);
}

internal sealed partial class RoadPlanChecks
{
    // Rule 3 samples the ground every quarter of the node spacing.
    private const int PointsPerSpacing = 4;

    public bool IsFootbridge(int section) => _plan.Sections[section].IsDeck;

    /// <summary>The deck and the pillars of a footbridge (F5).</summary>
    public RoadWorkCost FootbridgeCostOf(int section)
    {
        var samples = GapsUnder(section);

        // The trapezium rule over the height from the natural ground to the deck.
        var doubled = samples.Zip(samples.Skip(1)).Aggregate(
            (Int128)0,
            (sum, pair) => sum + ((Int128)(Math.Max(0, pair.First.Fine) + Math.Max(0, pair.Second.Fine))
                * (pair.Second.DistanceMm - pair.First.DistanceMm)));
        var areaMm2 = (long)Exact.Rounded(doubled, 2 * GroundSurface.FineOfMm(1));

        return RoadWorkCost.Footbridge(samples[^1].DistanceMm, areaMm2, _rules.Footbridge!.Rates);
    }

    /// <summary>The deepest water under the axis of a section today.</summary>
    public int WaterDepthUnder(int section, IRoadWaterReader water) =>
        PointsAlong(section).Max(sample => water.DepthMm(CellAt(sample.Point)));

    private IEnumerable<ClassedReason> FootbridgeReasonsOf(int section)
    {
        var stops = _topology[section].Stops;
        foreach (var stop in stops.Where(stop => stop.Kind == RoadStopKind.OnSection))
        {
            if (_roads.Section(new(stop.EntityId)).TypeId == _rules.Footbridge?.TypeId)
            {
                yield return ClassedReason.NotBuildable(FootbridgePlan.JunctionOnDeck, stop.EntityId);
            }
        }

        if (!IsFootbridge(section) || _topology[section].Axis.Length < 2)
        {
            yield break;
        }

        if (stops.Length > 2)
        {
            yield return ClassedReason.NotBuildable(FootbridgePlan.JunctionOnDeck, 0);
        }

        var tallest = GapsUnder(section).Max(sample => sample.Fine);
        var max = _rules.Footbridge!.MaxPierHeightMm;
        if (tallest > GroundSurface.FineOfMm(max))
        {
            var height = (long)Exact.Rounded(tallest, GroundSurface.FineOfMm(1));
            yield return ClassedReason.NotBuildable(FootbridgePlan.PillarTooTall, height, max);
        }
    }

    // The height of the deck over the natural ground, in the fine units of the ground.
    private List<(long DistanceMm, long Fine)> GapsUnder(int section)
    {
        var deckAt = _elevation.HeightsAlong(section, _plan.Sections[section], _topology[section]);
        var ground = new GroundSurface(_terrain);

        return [.. PointsAlong(section).Select(sample => (
            sample.DistanceMm,
            ((long)deckAt(sample.DistanceMm) * GroundSurface.FinePerTenthMm) - ground.FineAt(sample.Point)))];
    }

    // Points of the axis no farther apart than a quarter of the node spacing, its ends and vertices included.
    private IEnumerable<(long DistanceMm, Mm2 Point)> PointsAlong(int section)
    {
        var axis = _topology[section].Axis;
        var lengths = TerrainFollowingProfile.LengthsOf(axis.AsSpan());
        var step = Math.Max(1, _rules.MinNodeSpacingMm / PointsPerSpacing);
        yield return (0, axis[0]);
        for (var i = 1; i < axis.Length; i++)
        {
            var (from, to) = (axis[i - 1], axis[i]);
            var run = lengths[i] - lengths[i - 1];
            var parts = (int)((run + step - 1) / step);
            for (var part = 1; part <= parts; part++)
            {
                var x = from.X + (long)Exact.Rounded((Int128)((long)to.X - from.X) * part, parts);
                var z = from.Z + (long)Exact.Rounded((Int128)((long)to.Z - from.Z) * part, parts);
                yield return (lengths[i - 1] + (long)Exact.Rounded((Int128)run * part, parts), new((int)x, (int)z));
            }
        }
    }

    private CellIndex CellAt(Mm2 point) => _shape.IndexOf(new(
        Math.Clamp(point.X / GridResolve.CellSizeMm, 0, _shape.WidthCells - 1),
        Math.Clamp(point.Z / GridResolve.CellSizeMm, 0, _shape.HeightCells - 1)));
}
