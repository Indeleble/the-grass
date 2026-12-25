using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Simulation.Vegetation;

namespace TheGrass.Content;

/// <summary>How the parameters of vegetation are loaded from data/.</summary>
public static class VegetationBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "vegetation";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "ecology/vegetation/vegetation.jsonc";

    private const string Fertilities = "substrate_fertility";
    private const string Moisture = "provisional_moisture";

    // What the migration from version 1 writes: the values of the base game when version 2 came, frozen here because
    // the migration must give the same result whatever data/ says later. The balance is in data/.
    private static readonly (string Key, decimal Value)[] VersionTwoMoistureValues =
    [
        ("near_water_pct", 60m),
        ("full_distance_m", 4m),
        ("reach_m", 12m),
        ("dry_ground_pct", 10m),
    ];

    /// <summary>The file, with its restrictions, which its schema cannot write. They read the substrates.</summary>
    public static ParameterBinding Parameters =>
        ParameterBinding.Of(Name, DataPath, Migrations(), Typed)
            .CheckedBy(new Restrictions());

    // Version 2 (vegetacion 040): the moisture by the distance to the water arrives, which version 1 did not know.
    private static SchemaMigrations Migrations()
    {
        var migrations = new SchemaMigrations(2);
        migrations.Register(1, tree =>
        {
            var moisture = new JsonObject();
            foreach (var (key, value) in VersionTwoMoistureValues)
            {
                moisture[key] = value;
            }

            tree[Moisture] = moisture;
        });
        return migrations;
    }

    private static VegetationParameters Typed(SourceEntry file, ICollection<ContentError> errors)
    {
        double Real(string pointer)
        {
            if (!file.Quantities.TryReal(pointer, out var real, out var error))
            {
                errors.Add(error);
            }

            return real;
        }

        double Root(string name) => Real(JsonPointerText.Child(string.Empty, name));
        double MoistureOf(string name) => Real($"/{Moisture}/{name}");

        return new VegetationParameters
        {
            Herb = new HerbParameters
            {
                MinSoilFactor = Root("min_soil_factor_herb"),
                MinMoisturePct = Root("herb_min_moisture_pct"),
                MaxMoisturePct = Root("herb_max_moisture_pct"),
                MoistureMarginPct = Root("herb_moisture_margin_pct"),
                MoistureMemoryDays = Root("herb_moisture_memory_days"),
                MinFertility = Root("herb_min_fertility"),
                OptimalFertility = Root("herb_optimal_fertility"),
                ShadeTolerance = Root("herb_shade_tolerance"),
                CropCoefficient = Root("herb_crop_coefficient"),
                GrowthPerDay = Root("herb_growth_per_day"),
                WitheringPerDay = Root("herb_withering_per_day"),
                BiomassKgPerM2 = Root("herb_biomass_kg_m2"),
            },
            ProvisionalMoisture = new ProvisionalMoistureParameters
            {
                NearWaterPct = MoistureOf("near_water_pct"),
                FullDistanceM = MoistureOf("full_distance_m"),
                ReachM = MoistureOf("reach_m"),
                DryGroundPct = MoistureOf("dry_ground_pct"),
            },
            Fertility = [.. file.Value[Fertilities]!.AsArray().Select((entry, index) => new SubstrateFertility(
                entry!["substrate"]!.GetValue<string>(),
                Real($"/{Fertilities}/{index}/fertility")))],
        };
    }

    private sealed class Restrictions : ICrossValidator
    {
        public string Id => "vegetation.restrictions";

        public IReadOnlyList<string> Reads => [Name, SubstrateBinding.Name];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            ArgumentNullException.ThrowIfNull(tables);
            var file = tables[Name];
            var values = file.Document.Root!;
            var substrates = tables[SubstrateBinding.Name].Document.Root![SubstrateBinding.Name]!.AsArray()
                .Select(substrate => (
                    Id: substrate!["id"]!.GetValue<string>(),
                    IsSoil: substrate["type"]!.GetValue<string>() != "rock"))
                .ToImmutableArray();
            var report = new FileReport(file.File, file.Document);
            return RangesBackwards(values)
                .Concat(SoilWithoutFertility(values, substrates))
                .Concat(SurplusFertility(values, substrates))
                .Select(broken => report.At(broken.Pointer, broken.Reason));
        }

        private static IEnumerable<(string Pointer, string Reason)> RangesBackwards(JsonNode values) =>
            new[]
            {
                (Block: string.Empty, Lower: "herb_min_moisture_pct", Upper: "herb_max_moisture_pct"),
                (Block: string.Empty, Lower: "herb_min_fertility", Upper: "herb_optimal_fertility"),
                (Block: $"/{Moisture}", Lower: "full_distance_m", Upper: "reach_m"),
                (Block: $"/{Moisture}", Lower: "dry_ground_pct", Upper: "near_water_pct"),
            }
            .Select(range => (Range: range, Node: range.Block.Length == 0 ? values : values[Moisture]!))
            .Where(at => Number(at.Node, at.Range.Lower) >= Number(at.Node, at.Range.Upper))
            .Select(at => (
                JsonPointerText.Child(at.Range.Block, at.Range.Lower),
                $"{at.Range.Lower} = {Text(Number(at.Node, at.Range.Lower))} must be below "
                    + $"{at.Range.Upper} = {Text(Number(at.Node, at.Range.Upper))}"));

        private static IEnumerable<(string Pointer, string Reason)> SoilWithoutFertility(
            JsonNode values, ImmutableArray<(string Id, bool IsSoil)> substrates)
        {
            var listed = Listed(values).ToHashSet(StringComparer.Ordinal);
            return substrates.Where(substrate => substrate.IsSoil && !listed.Contains(substrate.Id))
                .Select(substrate => ($"/{Fertilities}", $"soil substrate '{substrate.Id}' has no fertility"));
        }

        // Rock takes none, and no substrate takes two.
        private static IEnumerable<(string Pointer, string Reason)> SurplusFertility(
            JsonNode values, ImmutableArray<(string Id, bool IsSoil)> substrates)
        {
            var rock = substrates.Where(substrate => !substrate.IsSoil)
                .Select(substrate => substrate.Id)
                .ToHashSet(StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (id, index) in Listed(values).Select((id, index) => (id, index)))
            {
                var pointer = $"/{Fertilities}/{index}/substrate";
                if (rock.Contains(id))
                {
                    yield return (pointer, $"substrate '{id}' is rock and takes no fertility");
                }
                else if (!seen.Add(id))
                {
                    yield return (pointer, $"substrate '{id}' has two fertilities");
                }
            }
        }

        private static IEnumerable<string> Listed(JsonNode values) =>
            values[Fertilities]!.AsArray().Select(entry => entry!["substrate"]!.GetValue<string>());

        private static decimal Number(JsonNode node, string key) => node[key]!.GetValue<decimal>();

        private static string Text(decimal value) => value.ToString("0.####", CultureInfo.InvariantCulture);
    }
}
