using System;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Simulation.Session;

/// <summary>
/// The rules of the roads of a game, from the tables of data/ (story montaje-019a-1). It only converts units and
/// types.
/// </summary>
internal static class SessionRoadRules
{
    // Unit conversions, not design values.
    private const int MillimetresPerMetre = 1_000;
    private const int MillisecondsPerHour = 3_600_000;
    private const int PartsPerMillion = 1_000_000;
    private const int CubicCentimetresPerCubicMetre = 1_000_000;

    public static RoadPlanRules From(SessionBase game)
    {
        var types = TypesOf(game.Table<RoadType>());
        var junctions = game.Table<RoadJunctionParameters>().Get(0);
        var nodeSpacingMm = Millimetres(game.Table<RoadLimitParameters>().Get(0).MinNodeSpacingM);

        return new RoadPlanRules(
            types.Max(type => Millimetres(type.MaxWidthM)),
            junctions.Shape,
            new JunctionLimits(junctions.Angles, junctions.MaxBranches, nodeSpacingMm, junctions.MinDistance),
            ElevationOf(game.Table<RoadMovementParameters>().Get(0), junctions, types),
            [.. types.Select(LimitsOf)],
            [.. types.Select(type => new Duration((long)Math.Round(type.BuildHoursPerM2 * MillisecondsPerHour)))])
        {
            Footbridge = FootbridgeOf(game, types),
        };
    }

    // The type marked as footbridge, of which validation admits one at most; data without any has no footbridges.
    private static RoadFootbridgeRules? FootbridgeOf(SessionBase game, RoadType[] types)
    {
        var type = Array.FindIndex(types, each => each.IsFootbridge);
        if (type < 0)
        {
            return null;
        }

        var footbridge = game.Table<RoadMovementParameters>().Get(0).Footbridge;
        return new(
            type, Millimetres(footbridge.MaxPierHeightM), Millimetres(footbridge.MaxPierSpacingM),
            Millimetres(footbridge.MinClearanceHeightM), WorkRatesOf(game));
    }

    /// <summary>The rates that price the work of a road, from the data of terraforming and of road movement.</summary>
    public static RoadWorkRates WorkRatesOf(SessionBase game)
    {
        var footbridge = game.Table<RoadMovementParameters>().Get(0).Footbridge;
        return new RoadWorkRates(
            game.Table<TerraformingParameters>().Get(0).PlantRemoval,
            Hours(footbridge.DeckBuildHoursPerM),
            Hours(footbridge.PierBuildHoursPerM2),
            CubicMetres(footbridge.DeckWoodM3PerM),
            CubicMetres(footbridge.PierWoodM3PerM2));
    }

    private static Duration Hours(double hours) => new((long)Math.Round(hours * MillisecondsPerHour));

    private static Volume CubicMetres(double metres) => new((long)Math.Round(metres * CubicCentimetresPerCubicMetre));

    // In the order of the table, which is that of the type ids.
    private static RoadType[] TypesOf(IContentTable<RoadType> table) =>
        [.. Enumerable.Range(0, table.Count).Select(table.Get)];

    private static RoadTypeLimits LimitsOf(RoadType type) =>
        new(
            Millimetres(type.MinCurveRadiusM), Millimetres(type.MinWidthM), Millimetres(type.MaxWidthM),
            type.IsFootbridge);

    private static RoadElevationRules ElevationOf(
        RoadMovementParameters movement, RoadJunctionParameters junctions, RoadType[] types) => new(
            Millimetres(movement.SmoothingLengthM),
            Millimetres(movement.MaxTerrainAdjustmentM),
            junctions.RampMm,
            [.. types.Select(MaxRisePpm)]);

    // Rounded down: to the nearest, a road could be steeper than the maximum slope of its type.
    // [PREGUNTA: aplicada la recomendada — the tangent of map generation, which is already deterministic, instead
    // of a new integer function]
    private static int MaxRisePpm(RoadType type) =>
        (int)Math.Floor(WadiSection.Tangent(type.MaxSlopeDeg) * PartsPerMillion);

    private static int Millimetres(double metres) => (int)Math.Round(metres * MillimetresPerMetre);
}
