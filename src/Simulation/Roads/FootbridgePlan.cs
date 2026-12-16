using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>The footbridge of data/ (roads rule 9). It is a road type: its deck takes the slope, the width and
/// the radius of that type.</summary>
/// <param name="TypeId">The road type whose sections are footbridges.</param>
/// <param name="MaxPierHeightMm">`max_pier_height_m`.</param>
/// <param name="MaxPierSpacingMm">`max_pier_spacing_m`: the longest span of its wood.</param>
/// <param name="MinClearanceMm">`min_clearance_height_m`: what a person needs under a deck.</param>
/// <param name="Rates">The work and wood of its deck and pillars (F5).</param>
public sealed record RoadFootbridgeRules(
    int TypeId, int MaxPierHeightMm, int MaxPierSpacingMm, int MinClearanceMm, RoadWorkRates Rates);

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

    /// <summary>Not buildable: the ground cuts the deck. Parameter: how far it stands above it at worst, in mm.
    /// </summary>
    public const string DeckCutsTerrain = "deck_cuts_terrain";

    /// <summary>Note: water under a footbridge of the plan today. Parameters: the section of the plan and its
    /// depth in mm.</summary>
    public const string WaterDepthNote = "water_depth";

    /// <summary>Not buildable: a deck leaves less than the clearance over a road. Parameters: what it leaves and
    /// the clearance, in mm.</summary>
    public const string DeckClearance = "deck_clearance";

    /// <summary>Not buildable: the span over a road is longer than the wood gives. Parameters: the span and the
    /// maximum, in mm.</summary>
    public const string SpanOverRoad = "span_over_road";

    /// <summary>Not buildable: a pillar would stand on a road that is no access. Parameter: its cell.</summary>
    public const string PierOnRoad = "pier_on_road";

    /// <summary>Not buildable: a road goes through the cell of a pillar. Parameter: the footbridge section id.
    /// </summary>
    public const string CrossesPier = "crosses_pier";

    /// <summary>Not buildable: a deck over a building. Parameter: the first such cell.</summary>
    public const string DeckOverBuilding = "deck_over_building";

    /// <summary>Not buildable: a deck over a stockpile. Parameter: the first such cell.</summary>
    public const string DeckOverStockpile = "deck_over_stockpile";

    /// <summary>A road and a footbridge pass one over the other: neither joins, reuses nor overlaps the other
    /// for meeting seen from above.</summary>
    internal static bool AreOnTwoLevels(IRoadRulesReader rules, int typeId, int otherTypeId) =>
        rules.Footbridge is { } footbridge && (typeId == footbridge.TypeId) != (otherTypeId == footbridge.TypeId);

    // A deck is a ramp between its two ends, and the second one gives way to the limit of the player (rule 9).
    internal static RoadPlan Normalised(RoadPlan plan, IRoadRulesReader rules) =>
        new([.. plan.Sections.Select(section => section.TypeId == rules.Footbridge?.TypeId
            ? section with { ProfileMode = RoadProfileMode.FixedGrade, IsDeck = true }
            : section)]);
}

/// <summary>A road or a deck seen from the side: its axis, its width and the height of its surface.</summary>
/// <param name="FineAt">The height at a distance along the axis and a point, in the fine units of the ground.
/// </param>
internal readonly record struct LevelledStrip(ReadOnlyMemory<Mm2> Axis, int WidthMm, Func<long, Mm2, long> FineAt)
{
    /// <summary>The least height of this strip over another one, where both meet seen from above; null where
    /// they do not meet.</summary>
    public long? LeastGapOver(LevelledStrip below, int stepMm)
    {
        var axis = Axis.ToArray();
        var lengths = TerrainFollowingProfile.LengthsOf(axis);
        var halfSquared = (long)(below.WidthMm / 2) * (below.WidthMm / 2);
        long? least = null;
        for (var i = 1; i < axis.Length; i++)
        {
            foreach (var (distance, point) in Probes(axis[i - 1], axis[i], lengths[i - 1], lengths[i], stepMm))
            {
                var foot = RoadPlanTopology.ClosestOn(below.Axis, point);
                if (foot.SquaredDistanceMm2 <= halfSquared)
                {
                    var gap = FineAt(distance, point) - below.FineAt(foot.LengthAlongMm, point);
                    least = Math.Min(least ?? gap, gap);
                }
            }
        }

        return least;
    }

    // A grid of points over the width between two vertices of the axis, with its distance along it.
    private IEnumerable<(long DistanceMm, Mm2 Point)> Probes(Mm2 from, Mm2 to, long fromMm, long toMm, int stepMm)
    {
        var (dx, dz, run) = ((long)to.X - from.X, (long)to.Z - from.Z, toMm - fromMm);
        if (run == 0)
        {
            yield break;
        }

        var parts = (int)((run + stepMm - 1) / stepMm);
        var lanes = (WidthMm + stepMm - 1) / stepMm;
        for (var part = 0; part <= parts; part++)
        {
            for (var lane = 0; lane <= lanes; lane++)
            {
                var across = ((long)WidthMm * lane / lanes) - (WidthMm / 2);
                var x = from.X + (long)Exact.Rounded((Int128)dx * part, parts) - (long)Exact.Rounded((Int128)dz * across, run);
                var z = from.Z + (long)Exact.Rounded((Int128)dz * part, parts) + (long)Exact.Rounded((Int128)dx * across, run);
                yield return (fromMm + (long)Exact.Rounded((Int128)run * part, parts), new((int)x, (int)z));
            }
        }
    }
}

internal sealed partial class RoadPlanChecks
{
    // Rule 3 samples the ground every quarter of the node spacing.
    private const int PointsPerSpacing = 4;

    public bool IsFootbridge(int section) => _plan.Sections[section].IsDeck;

    /// <summary>The pillars of a footbridge; none for any other section.</summary>
    public ImmutableArray<FootbridgePier> PiersOf(int section) => IsFootbridge(section)
        ? PiersAlong(_topology[section].Axis.AsSpan(), OnTheOtherLevel(section))
        : [];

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

        if (_topology[section].Axis.Length < 2)
        {
            yield break;
        }

        if (!IsFootbridge(section))
        {
            foreach (var reason in DecksOverReasonsOf(section))
            {
                yield return reason;
            }

            yield break;
        }

        if (stops.Length > 2)
        {
            yield return ClassedReason.NotBuildable(FootbridgePlan.JunctionOnDeck, 0);
        }

        foreach (var reason in DeckAndPierReasonsOf(section).Concat(CrossingReasonsOf(section)))
        {
            yield return reason;
        }
    }

    private ImmutableArray<FootbridgePier> PiersAlong(ReadOnlySpan<Mm2> axis, IReadOnlyList<NearSection> under) =>
        FootbridgePiers.Along(
            axis, _rules.Footbridge!.MaxPierSpacingMm, _shape,
            FootbridgePiers.SpansOver(axis, _shape, CellsOf(under).Contains));

    private HashSet<CellIndex> CellsOf(IEnumerable<NearSection> sections) =>
        [.. sections.SelectMany(near => CellsUnder(near.Axis, near.Section.WidthMm))];

    private IEnumerable<CellIndex> CellsUnder(ReadOnlyMemory<Mm2> axis, int widthMm) => RoadPlanSurface
        .Strip(_shape, new(axis, [axis], widthMm), (_, _) => 0)
        .Select(cell => cell.Cell);

    // The sections of the network on the other level that no end of the plan section joins: for a footbridge,
    // the roads under it without its accesses, and for a road the footbridges over it (rule 9).
    private List<NearSection> OnTheOtherLevel(int section)
    {
        var (topology, planned) = (_topology[section], _plan.Sections[section]);
        var ends = new[] { topology.Stops[0], topology.Stops[^1] };

        return [.. RoadPlanTopology.Near(_roads, _rules, topology.Axis.AsSpan(), planned.WidthMm)
            .Where(near => FootbridgePlan.AreOnTwoLevels(_rules, planned.TypeId, near.Section.TypeId))
            .Where(near => !ends.Any(end => Shares(end, near.Section)))];
    }

    // What a footbridge of the plan asks of what is under it (rule 9).
    private IEnumerable<ClassedReason> CrossingReasonsOf(int section)
    {
        var (axis, planned) = (_topology[section].Axis.AsMemory(), _plan.Sections[section]);
        var under = OnTheOtherLevel(section);
        var deck = new LevelledStrip(axis, planned.WidthMm, PlannedSurfaceOf(section));
        foreach (var near in under)
        {
            foreach (var reason in ClearanceReasons(deck, new(near.Axis, near.Section.WidthMm, ExistingSurfaceOf(near))))
            {
                yield return reason;
            }
        }

        var roadCells = CellsOf(under);
        foreach (var span in FootbridgePiers.SpansOver(axis.Span, _shape, roadCells.Contains))
        {
            var max = _rules.Footbridge!.MaxPierSpacingMm;
            var tenths = span.ToTenthMm - span.FromTenthMm;
            if (tenths > (long)max * GroundSurface.TenthMmPerMm)
            {
                // Rounded up, so that a span over the maximum is never reported as the maximum.
                var mm = (tenths + GroundSurface.TenthMmPerMm - 1) / GroundSurface.TenthMmPerMm;
                yield return ClassedReason.NotBuildable(FootbridgePlan.SpanOverRoad, mm, max);
            }
        }

        foreach (var pier in PiersOf(section).Where(pier => roadCells.Contains(pier.Cell)))
        {
            yield return ClassedReason.NotBuildable(FootbridgePlan.PierOnRoad, pier.Cell.Value);
        }

        foreach (var reason in ObstacleReasonsOf(section))
        {
            yield return reason;
        }
    }

    private IEnumerable<ClassedReason> ObstacleReasonsOf(int section)
    {
        if (_obstacles is not { } obstacles)
        {
            yield break;
        }

        var cells = CellsUnder(_topology[section].Axis.AsMemory(), _plan.Sections[section].WidthMm).ToList();
        foreach (var (obstacle, code) in new[]
        {
            (DeckObstacle.Building, FootbridgePlan.DeckOverBuilding),
            (DeckObstacle.Stockpile, FootbridgePlan.DeckOverStockpile),
        })
        {
            foreach (var cell in cells.Where(cell => obstacles.At(cell) == obstacle).Take(1))
            {
                yield return ClassedReason.NotBuildable(code, cell.Value);
            }
        }
    }

    // What the footbridges of the network ask of a road of the plan that passes under them (rule 9).
    private IEnumerable<ClassedReason> DecksOverReasonsOf(int section)
    {
        var (axis, planned) = (_topology[section].Axis.AsMemory(), _plan.Sections[section]);
        var road = new LevelledStrip(axis, planned.WidthMm, PlannedSurfaceOf(section));
        var cells = CellsUnder(axis, planned.WidthMm).ToHashSet();
        foreach (var deck in OnTheOtherLevel(section))
        {
            var strip = new LevelledStrip(deck.Axis, deck.Section.WidthMm, NodeSurfaceOf(deck));
            foreach (var reason in ClearanceReasons(strip, road))
            {
                yield return reason;
            }

            if (PiersAlong(deck.Axis.Span, RoadsBefore(deck)).Any(pier => cells.Contains(pier.Cell)))
            {
                yield return ClassedReason.NotBuildable(FootbridgePlan.CrossesPier, deck.Section.Id.Value);
            }
        }
    }

    // The pillars of a footbridge of the network stand where the roads older than it put them: a road traced
    // under it later kept off them and does not move them.
    private List<NearSection> RoadsBefore(NearSection deck) =>
        [.. RoadPlanTopology.Near(_roads, _rules, deck.Axis.Span, deck.Section.WidthMm)
            // By road, not by section: the parts of a split section keep their road and get new ids.
            .Where(near => near.Section.Road < deck.Section.Road)
            .Where(near => FootbridgePlan.AreOnTwoLevels(_rules, deck.Section.TypeId, near.Section.TypeId))
            .Where(near => !SharesANode(deck.Section, near.Section))];

    private static bool SharesANode(RoadSection one, RoadSection other) =>
        one.Start == other.Start || one.Start == other.End || one.End == other.Start || one.End == other.End;

    private IEnumerable<ClassedReason> ClearanceReasons(LevelledStrip deck, LevelledStrip road)
    {
        var step = Math.Min(Math.Max(1, _rules.MinNodeSpacingMm / PointsPerSpacing), Math.Max(1, road.WidthMm / 2));
        var min = _rules.Footbridge!.MinClearanceMm;
        if (deck.LeastGapOver(road, step) is { } gap && gap < GroundSurface.FineOfMm(min))
        {
            // Rounded down, so that a short gap is never reported as enough.
            var fine = GroundSurface.FineOfMm(1);
            var mm = (gap / fine) - (gap % fine < 0 ? 1 : 0);
            yield return ClassedReason.NotBuildable(FootbridgePlan.DeckClearance, mm, min);
        }
    }

    private Func<long, Mm2, long> PlannedSurfaceOf(int section)
    {
        var heightAt = _elevation.HeightsAlong(section, _plan.Sections[section], _topology[section]);

        return (distance, _) => (long)heightAt(distance) * GroundSurface.FinePerTenthMm;
    }

    // A fixed grade not yet built will stand over the ground of today; a built one is that ground.
    private Func<long, Mm2, long> ExistingSurfaceOf(NearSection road)
    {
        var ground = new GroundSurface(_terrain);
        if (road.Section.ProfileMode != RoadProfileMode.FixedGrade)
        {
            return (_, point) => ground.FineAt(point);
        }

        var grade = NodeSurfaceOf(road);

        return (distance, point) => Math.Max(ground.FineAt(point), grade(distance, point));
    }

    // The straight ramp between the two nodes of a section of the network.
    private Func<long, Mm2, long> NodeSurfaceOf(NearSection near)
    {
        var (start, end) = (_roads.Node(near.Section.Start).HeightTenthMm, _roads.Node(near.Section.End).HeightTenthMm);
        var length = Math.Max(1, TerrainFollowingProfile.LengthsOf(near.Axis.Span)[^1]);

        return (distance, _) =>
            (start + (long)Exact.Rounded((Int128)((long)end - start) * distance, length)) * GroundSurface.FinePerTenthMm;
    }

    // The physical limits of rule 9.
    private IEnumerable<ClassedReason> DeckAndPierReasonsOf(int section)
    {
        var intrusion = IntrusionOf(section);
        if (intrusion > 0)
        {
            // Rounded up, so that a cut is never reported as none.
            var cut = (intrusion + GroundSurface.FineOfMm(1) - 1) / GroundSurface.FineOfMm(1);
            yield return ClassedReason.NotBuildable(FootbridgePlan.DeckCutsTerrain, cut);
        }

        var tallest = TallestPierOf(section);
        var max = _rules.Footbridge!.MaxPierHeightMm;
        if (tallest > GroundSurface.FineOfMm(max))
        {
            var height = (long)Exact.Rounded(tallest, GroundSurface.FineOfMm(1));
            yield return ClassedReason.NotBuildable(FootbridgePlan.PillarTooTall, height, max);
        }
    }

    private long IntrusionOf(int section)
    {
        var deckAt = _elevation.HeightsAlong(section, _plan.Sections[section], _topology[section]);

        return FootbridgeGeometry.Intrusion(
            [.. PointsAlong(section)], _plan.Sections[section].WidthMm,
            distance => (long)deckAt(distance) * GroundSurface.FinePerTenthMm, new GroundSurface(_terrain));
    }

    // From the natural ground to the deck, only where a pillar stands.
    private long TallestPierOf(int section)
    {
        var deckAt = _elevation.HeightsAlong(section, _plan.Sections[section], _topology[section]);
        var ground = new GroundSurface(_terrain);

        return PiersOf(section).Max(pier => GapAt(
            deckAt, ground, (long)Exact.Rounded(pier.DistanceTenthMm, GroundSurface.TenthMmPerMm), pier.Point));
    }

    private static long GapAt(Func<long, int> deckAt, GroundSurface ground, long distanceMm, Mm2 point) =>
        ((long)deckAt(distanceMm) * GroundSurface.FinePerTenthMm) - ground.FineAt(point);

    // The height of the deck over the natural ground, in the fine units of the ground.
    private List<(long DistanceMm, long Fine)> GapsUnder(int section)
    {
        var deckAt = _elevation.HeightsAlong(section, _plan.Sections[section], _topology[section]);
        var ground = new GroundSurface(_terrain);

        return [.. PointsAlong(section).Select(sample => (
            sample.DistanceMm, GapAt(deckAt, ground, sample.DistanceMm, sample.Point)))];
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
