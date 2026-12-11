using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Simulation.Time;

namespace TheGrass.Content;

/// <summary>
/// What the list of species must give so that every map can be generated with its starting plants
/// (generation F4: V15, V16, V21, V23 and V24), and what every species must give at all.
/// </summary>
public sealed class StarterPlantRules : ICrossValidator
{
    private const double SquareMetresPerHectare = 10_000;

    public string Id => "map_generation.starter_plants";

    public IReadOnlyList<string> Reads => [MapGenerationBinding.Name, SpeciesBinding.Name, WorldTimeBinding.Name];

    public IReadOnlyList<string> RunsAfter => [];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
    {
        ArgumentNullException.ThrowIfNull(tables);
        var map = new MapChecks(tables[MapGenerationBinding.Name]);
        var list = tables[SpeciesBinding.Name];
        var species = SpeciesOf(list);
        var factor = CalendarFactorOf(tables[WorldTimeBinding.Name]);
        return EachSpecies(list, species)
            .Concat(Density(map))
            .Concat(StartingWood(map, list, species, factor))
            .Concat(Patch(map, list, species, factor));
    }

    // Matter is not lost: every plant gives something, and dry ground gives residue and no timber.
    private static IEnumerable<ContentError> EachSpecies(ContentFile list, IReadOnlyList<Plant> species)
    {
        var report = new FileReport(list.File, list.Document);
        foreach (var plant in species)
        {
            if (plant is { TimberCm3: 0, FirewoodCm3: 0, ResidueCm3: 0 })
            {
                yield return report.At(plant.Pointer, $"'{plant.Id}' gives no timber, firewood or residue");
            }
            else if (plant.IsXerophyte && (plant.TimberCm3 > 0 || plant.ResidueCm3 == 0))
            {
                yield return report.At(plant.Pointer, $"'{plant.Id}' is a xerophyte: no timber and some residue");
            }
        }
    }

    // The densities of the starting plants: help, not a wood nor a plantation.
    private static IEnumerable<ContentError> Density(MapChecks map)
    {
        var radius = map["start_vegetation_radius_m"];
        var disc = Math.PI * radius * radius;
        var plants = map["max_start_plants_world"];
        var startCap = map["max_start_plant_density_per_ha"] * disc / SquareMetresPerHectare;
        if (plants > startCap)
        {
            yield return map.Error(
                "V15", "max_start_plants_world",
                $"must be at most {Text(startCap)}, the plants its density holds in the radius",
                "max_start_plant_density_per_ha", "start_vegetation_radius_m");
        }

        // The flat of the start and its blend take no plants (ADR-0009 D10).
        var cleared = map["start_flat_radius_m"] + map["finishing_blend_width_m"];
        var patchRadius = map["nopal_patch_radius_m"];
        var ring = Math.PI * ((patchRadius * patchRadius) - (cleared * cleared));
        var patchCap = map["max_nopal_patch_density_per_ha"] * ring / SquareMetresPerHectare;
        if (map["max_nopal_patch_plants_world"] > patchCap)
        {
            yield return map.Error(
                "V24", "max_nopal_patch_plants_world",
                $"must be at most {Text(patchCap)}, the plants its density holds outside the start flat",
                "max_nopal_patch_density_per_ha", "nopal_patch_radius_m", "start_flat_radius_m",
                "finishing_blend_width_m");
        }
    }

    // V16 and V21 count on one species: the one of most timber that can grow where the plants go.
    private static IEnumerable<ContentError> StartingWood(
        MapChecks map, ContentFile list, IReadOnlyList<Plant> species, (long Numerator, long Denominator) factor)
    {
        var zone = TextsOf(list.Document.Root!, "start_zone_substrates");

        // The disc around the pond reaches every distance to water from 0 to its radius.
        var radius = map["start_vegetation_radius_m"];
        var best = species
            .Where(plant => plant.Substrates.Overlaps(zone) && plant.MinWaterDistanceM <= radius)
            .OrderByDescending(plant => plant.TimberCm3)
            .ThenBy(plant => plant.Id, StringComparer.Ordinal)
            .FirstOrDefault();
        var plants = (long)map["max_start_plants_world"];
        var name = best is null ? "no species" : $"'{best.Id}'";

        if ((Int128)plants * (best?.TimberCm3 ?? 0) < map.CubicCentimetres("min_start_timber_m3"))
        {
            yield return map.Error(
                "V16", "max_start_plants_world", $"of {name} do not give the timber of the start",
                "min_start_timber_m3");
        }

        // k is applied here and not in data/ (user's decision, 2026-11-30).
        var needed = (Int128)map.CubicCentimetres("min_start_firewood_m3") * factor.Numerator;
        if ((Int128)plants * (best?.FirewoodCm3 ?? 0) * factor.Denominator < needed)
        {
            yield return map.Error(
                "V21", "max_start_plants_world",
                $"of {name} do not give the firewood of the start, times a calendar factor of "
                    + $"{factor.Numerator}/{factor.Denominator}",
                "min_start_firewood_m3");
        }
    }

    // The patch feeds the colony until its first harvest.
    private static IEnumerable<ContentError> Patch(
        MapChecks map, ContentFile list, IReadOnlyList<Plant> species, (long Numerator, long Denominator) factor)
    {
        var minimum = (long)map["min_nopal_patch_plants_world"];
        var bridge = list.Document.Root!["start_patch_bridge_food_kg"]!.GetValue<decimal>();
        var patch = species.FirstOrDefault(plant => plant.FormsStartPatch);
        var food = (decimal)minimum * (patch?.AdultFoodKg ?? 0);
        if (food * factor.Denominator < bridge * factor.Numerator)
        {
            var name = patch is null ? "no species" : $"'{patch.Id}'";
            yield return map.Error(
                "V23", "min_nopal_patch_plants_world",
                $"of {name} do not give start_patch_bridge_food_kg = {bridge.ToString(CultureInfo.InvariantCulture)} "
                    + $"times a calendar factor of {factor.Numerator}/{factor.Denominator}");
        }

        if (map["max_nopal_patch_plants_world"] < minimum)
        {
            yield return map.Error(
                "V23", "max_nopal_patch_plants_world", "must not be below the minimum of the patch",
                "min_nopal_patch_plants_world");
        }
    }

    private static List<Plant> SpeciesOf(ContentFile list) =>
        list.Document.Root![SpeciesBinding.Name]!.AsArray().Select((node, index) => new Plant(
            node!["id"]!.GetValue<string>(),
            JsonPointerText.Child(string.Empty, SpeciesBinding.Name) + "/" + index.ToString(CultureInfo.InvariantCulture),
            TextsOf(node, "substrates"),
            (double)Number(node, "min_water_distance_m"),
            CubicCentimetresOf(Number(node, "timber_per_plant_m3")),
            CubicCentimetresOf(Number(node, "firewood_per_plant_m3")),
            CubicCentimetresOf(Number(node, "residue_per_plant_m3")),
            node["is_xerophyte"]!.GetValue<bool>(),
            Number(node, "adult_food_kg"),
            node["forms_start_patch"]!.GetValue<bool>())).ToList();

    private static (long Numerator, long Denominator) CalendarFactorOf(ContentFile time)
    {
        var days = (int)Number(time.Document.Root!, "days_per_season");

        // The factor depends on the seasons alone: any step and start time do.
        var factor = new Simulation.Time.Calendar(Simulation.Time.Calendar.SecondsPerHalfHour, days, 0).Factor;
        return (factor.Numerator, factor.Denominator);
    }

    private static HashSet<string> TextsOf(JsonNode values, string name) =>
        values[name]!.AsArray().Select(item => item!.GetValue<string>()).ToHashSet(StringComparer.Ordinal);

    private static decimal Number(JsonNode values, string name) => values[name]!.GetValue<decimal>();

    private static long CubicCentimetresOf(decimal cubicMetres) => (long)(cubicMetres * 1_000_000);

    private static string Text(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    private sealed record Plant(
        string Id,
        string Pointer,
        HashSet<string> Substrates,
        double MinWaterDistanceM,
        long TimberCm3,
        long FirewoodCm3,
        long ResidueCm3,
        bool IsXerophyte,
        decimal AdultFoodKg,
        bool FormsStartPatch);

    /// <summary>The numbers of the map by name, and the errors that cite them.</summary>
    private sealed class MapChecks(ContentFile map)
    {
        public double this[string name] => (double)Number(map.Document.Root!, name);

        public long CubicCentimetres(string name) => CubicCentimetresOf(Number(map.Document.Root!, name));

        public ContentError Error(string rule, string key, string statement, params string[] others)
        {
            var cited = string.Concat(others.Select(other => $"; {other} = {Text(this[other])}"));
            return new FileReport(map.File, map.Document).At(
                JsonPointerText.Child(string.Empty, key), $"{rule}: {key} = {Text(this[key])} {statement}{cited}");
        }
    }
}
