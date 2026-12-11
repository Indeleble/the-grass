using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.MapGeneration;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>The plants of the generation (rule 8; CA-11a to CA-11d, CA-11g, CA-11l, CA-11o and CA-11p).</summary>
internal static partial class ValleyGuarantees
{
    private const double HectareM2 = 10_000;

    private static void CheckStarterPlants(Checked map, Report report)
    {
        var catalogue = ValleySeeds.Catalogue;
        var values = map.Data.Vegetation;
        var plants = map.Valley.Plants;
        var viability = new PlantViability(map.Valley.Relief, map.Valley.Column, map.Valley.Water, catalogue);
        report.Require(plants.Select(p => p.Cell).Distinct().Count() == plants.Count, "CA-11a", () => "shared cell");
        foreach (var plant in plants)
        {
            var species = catalogue.Species[plant.Species];
            report.Require(
                viability.IsViable(plant.Cell, plant.Species), "CA-11a", () => $"at {map.CentreOf(plant.Cell)}");
            report.Require(
                plant.AgeYears >= species.MinPlacementAgeYears && plant.AgeYears <= species.MaxPlacementAgeYears,
                "CA-11l",
                () => $"age {plant.AgeYears}");
        }

        var starter = plants.Where(p => p.Set == PlantSet.Starter).ToList();
        report.Require(starter.All(p => InStartZone(map, p.Cell)), "CA-11b");
        report.Require(starter.Select(p => p.Species).Distinct().Count() == 1, "CA-11c", () => "mixed species");
        var timber = starter.Sum(p => catalogue.Species[p.Species].Timber.CubicCentimetres);
        var firewood = starter.Sum(p => catalogue.Species[p.Species].Firewood.CubicCentimetres);
        report.Require(timber >= values.MinStartTimber.CubicCentimetres, "CA-11c", () => $"timber {timber}");
        report.Require(
            firewood * catalogue.CalendarFactor.Denominator
                >= values.MinStartFirewood.CubicCentimetres * catalogue.CalendarFactor.Numerator,
            "CA-11c",
            () => $"firewood {firewood}");

        // Two discs, which may overlap: their union is no smaller than one of them.
        var hectares = Math.PI * values.StartVegetationRadiusM * values.StartVegetationRadiusM / HectareM2;
        report.Require(
            starter.Count <= values.MaxStartPlants && starter.Count <= values.MaxStartPlantDensityPerHa * hectares,
            "CA-11c",
            () => $"{starter.Count} plants");
    }

    private static bool InStartZone(Checked map, int cell)
    {
        var start = map.Skeleton.Start.Centre;
        var radius = map.Data.Vegetation.StartVegetationRadiusM;
        var at = map.CentreOf(cell);
        if (at.DistanceTo(start) <= radius)
        {
            return true;
        }

        var pond = map.Cells(ValleyForm.Pond).Select(map.CentreOf).MinBy(start.DistanceTo);
        return at.DistanceTo(pond) <= radius;
    }

    private static void CheckOtherPlants(Checked map, Report report)
    {
        var plants = map.Valley.Plants.ToLookup(p => p.Set);
        CheckStand(map, [.. plants[PlantSet.PricklyPearStand]], report);
        CheckRiparian(map, [.. plants[PlantSet.Riparian]], report);
        CheckScattered(map, [.. plants[PlantSet.Scattered]], report);
    }

    private static void CheckStand(Checked map, List<GeneratedPlant> stand, Report report)
    {
        var values = map.Data.Vegetation;
        var start = map.Skeleton.Start.Centre;
        var cleared = map.Data.Start.StartFlatRadiusM + map.Data.Start.FinishingBlendWidthM;
        var places = stand.Select(p => map.CentreOf(p.Cell)).ToList();
        report.Require(
            stand.Count >= values.MinNopalPatchPlants && stand.Count <= values.MaxNopalPatchPlants,
            "CA-11o",
            () => $"{stand.Count} plants");
        report.Require(
            places.TrueForAll(at => at.DistanceTo(start) <= values.NopalPatchRadiusM), "CA-11o", () => "too far");
        report.Require(places.TrueForAll(at => at.DistanceTo(start) >= cleared), "CA-11p", () => "on the flat");

        // The hectare about each plant.
        var radius = Math.Sqrt(HectareM2 / Math.PI);
        report.Require(
            places.TrueForAll(at =>
                places.Count(other => other.DistanceTo(at) <= radius) <= values.MaxNopalPatchDensityPerHa),
            "CA-11p",
            () => "crowded");
    }

    private static void CheckRiparian(Checked map, List<GeneratedPlant> riparian, Report report)
    {
        var values = map.Data.Vegetation;
        var water = map.Valley.Water;
        var wet = water.Channel.Concat(water.Pond).Select(map.CentreOf).ToList();
        report.Require(
            riparian.TrueForAll(p => wet.Exists(w => w.DistanceTo(map.CentreOf(p.Cell)) <= values.RiparianWidthM)),
            "CA-11g",
            () => "away from the water");
        if (riparian.Count >= 100)
        {
            // The strip is about its width on each side of the channel.
            var hectares = 2 * values.RiparianWidthM * map.Data.River.MapSizeM / HectareM2;
            var density = riparian.Count / hectares;
            report.Require(
                density >= 0.8 * values.RiparianDensityPerHa && density <= 1.2 * values.RiparianDensityPerHa,
                "CA-11g",
                () => $"{density:F1} per hectare");
        }
    }

    private static void CheckScattered(Checked map, List<GeneratedPlant> scattered, Report report)
    {
        var catalogue = ValleySeeds.Catalogue;
        var start = map.Skeleton.Start.Centre;
        var radius = map.Data.Vegetation.StartVegetationRadiusM;
        var pond = map.Cells(ValleyForm.Pond).Select(map.CentreOf).MinBy(start.DistanceTo);
        bool Outside(int cell) =>
            map.CentreOf(cell).DistanceTo(start) > radius && map.CentreOf(cell).DistanceTo(pond) > radius;
        var kinds = Enumerable.Range(0, catalogue.Species.Count)
            .Where(k => catalogue.Species[k].IsXerophyte && !catalogue.Species[k].FormsStartPatch)
            .ToList();
        var viability = new PlantViability(map.Valley.Relief, map.Valley.Column, map.Valley.Water, catalogue);
        var viable = Enumerable.Range(0, map.Forms.Length)
            .Count(cell => kinds.Exists(kind => viability.IsViable(cell, kind)) && Outside(cell));
        var expected = Math.Round(
            map.Data.Vegetation.ScatteredXerophytesPerHa * viable * CellM * CellM / HectareM2);
        if (expected >= 100)
        {
            report.Require(
                scattered.Count >= 0.8 * expected && scattered.Count <= 1.2 * expected,
                "CA-11d",
                () => $"{scattered.Count} plants, expected {expected}");
        }
    }
}
