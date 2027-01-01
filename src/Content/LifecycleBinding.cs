using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Content;

/// <summary>How the life cycle of settlers is loaded from data/: its parameters and its lists of names.</summary>
public static class LifecycleBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "lifecycle";

    /// <summary>The data file of the parameters, relative to the content folder.</summary>
    public const string DataPath = "settlers/lifecycle/lifecycle.jsonc";

    /// <summary>The name of the lists of names in the content set, and of their only entry.</summary>
    public const string NamesName = "lifecycle_names";

    /// <summary>The data file of the names, relative to the content folder.</summary>
    public const string NamesDataPath = "settlers/lifecycle/names.jsonc";

    private static readonly string[] StageOrder = ["childhood", "adolescence", "adulthood", "maturity", "old_age"];

    private static readonly string[] NameListKeys = ["female_names", "male_names", "neutral_names"];

    private const string MortalityTable = "mortality_by_age";
    private const string MortalityFreeAge = "mortality_free_until_age_years";
    private const string AgeKey = "age_years";

    /// <summary>The names of the three lists.</summary>
    public static ParameterBinding Names =>
        ParameterBinding.Of(NamesName, NamesDataPath, new SchemaMigrations(1), (root, _) => TypedNames(root.Value))
            .CheckedBy(new NameRules());

    /// <returns>The parameters, with the rules between their values that the schema cannot write.</returns>
    public static ParameterBinding Parameters() =>
        ParameterBinding.Of(Name, DataPath, new SchemaMigrations(1), TypedParameters)
            .CheckedBy(new LifecycleRules());

    private static SettlerNames TypedNames(JsonObject values) =>
        new(TextsOf(values, "female_names"), TextsOf(values, "male_names"), TextsOf(values, "neutral_names"));

    private static List<string> TextsOf(JsonObject values, string name) =>
        [.. values[name]!.AsArray().Select(text => text!.GetValue<string>())];

    private static LifecycleDefinition TypedParameters(SourceEntry root, ICollection<ContentError> errors)
    {
        var read = new Reader(root, errors);
        return new LifecycleDefinition(
            read.Stages(),
            read.Number("childhood_end_age_years"),
            read.Number("adolescence_end_age_years"),
            read.Points(MortalityTable, "rate_per_year"),
            new HealthRisk(
                read.Number("health_reference_points"),
                read.Number("health_risk_slope"),
                read.Number("health_factor_min"),
                read.Number("health_factor_max")),
            read.Number("deprivation_risk_factor"),
            new PairRules(
                read.Number("pair_formation_rate_per_year"),
                read.Number("pair_min_age_years"),
                read.Number("pair_max_age_gap_years"),
                read.Number("widowhood_wait_years")),
            new ConceptionRules(
                read.Number("conception_rate_per_year"),
                read.Number("gestation_natural_days"),
                read.Number("postpartum_wait_years")),
            read.Points("female_fertility_by_age", "fertility"),
            read.Points("male_fertility_by_age", "fertility"),
            read.Number("female_probability"),
            new OrientationWeights(
                read.Number("orientation_weights/heterosexual"),
                read.Number("orientation_weights/homosexual"),
                read.Number("orientation_weights/bisexual")),
            new FuneraryRules(read.Number("funerary_min_viability"), TextsOf(root.Value, "funerary_species")),
            read.Number(MortalityFreeAge),
            CadencesOf(root.Value["publication_cadence"]!.AsObject()));
    }

    private static LifecycleCadences CadencesOf(JsonObject values)
    {
        PublicationCadence Of(string datum) => PublicationCadences.Parse(values[datum]!.GetValue<string>());

        return new(Of("identity"), Of("age"), Of("stage"), Of("pregnancy"), Of("death"), Of("summary"));
    }

    private static LifeStageId StageOf(string id) => id switch
    {
        "childhood" => LifeStageId.Childhood,
        "adolescence" => LifeStageId.Adolescence,
        "adulthood" => LifeStageId.Adulthood,
        "maturity" => LifeStageId.Maturity,
        "old_age" => LifeStageId.OldAge,
        _ => throw new UnreachableException("The schema only lets the five stages through."),
    };

    // The numbers are read exact; a number that is not one has been rejected by the schema before.
    private sealed class Reader(SourceEntry root, ICollection<ContentError> errors)
    {
        public Ratio Number(string name) => Number(root, $"/{name}");

        public List<LifeStage> Stages() =>
        [
            .. root.Value["stages"]!.AsArray().Select((stage, index) => new LifeStage(
                StageOf(stage!["id"]!.GetValue<string>()), Number(root, $"/stages/{index}/work_capacity"))),
        ];

        public List<AgePoint> Points(string table, string valueKey) =>
        [
            .. root.Value[table]!.AsArray().Select((_, index) => new AgePoint(
                Number(root, $"/{table}/{index}/{AgeKey}"), Number(root, $"/{table}/{index}/{valueKey}"))),
        ];

        private Ratio Number(SourceEntry entry, string pointer)
        {
            if (entry.Quantities.TryFactor(pointer, out var value, out var error))
            {
                return value;
            }

            errors.Add(error);
            return default;
        }
    }

    // The schema compares names by their code points: only in one normal form is that the same as by their letters.
    private sealed class NameRules : ICrossValidator
    {
        public string Id => "lifecycle.names";

        public IReadOnlyList<string> Reads => [NamesName];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            var data = tables[NamesName];
            var report = new FileReport(data.File, data.Document);
            foreach (var list in NameListKeys)
            {
                var names = TextsOf(data.Document.Root!.AsObject(), list);
                for (var index = 0; index < names.Count; index++)
                {
                    if (!names[index].IsNormalized(NormalizationForm.FormC))
                    {
                        yield return report.At($"/{list}/{index}", "must be written in Unicode normalisation form C");
                    }
                }
            }
        }
    }

    private sealed class LifecycleRules : ICrossValidator
    {
        public string Id => "lifecycle.rules";

        public IReadOnlyList<string> Reads => [Name];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            var data = tables[Name];
            var rules = new Checks(new FileReport(data.File, data.Document), data.Document.Root!.AsObject());
            return rules.StagesInOrder()
                .Concat(rules.EndsOfChildhoodAndAdolescence())
                .Concat(rules.AgesIncrease(MortalityTable))
                .Concat(rules.AgesIncrease("female_fertility_by_age"))
                .Concat(rules.AgesIncrease("male_fertility_by_age"))
                .Concat(rules.MortalityEndsInCertainDeath())
                .Concat(rules.MortalityStartsWithinTheTable())
                .Concat(rules.PairsStartAfterAdolescence())
                .Concat(rules.SomeOrientationHasWeight())
                .Concat(rules.TheLivingRowHasOneCadence());
        }
    }

    private sealed class Checks(FileReport report, JsonObject values)
    {
        public IEnumerable<ContentError> StagesInOrder()
        {
            var ids = values["stages"]!.AsArray().Select(stage => stage!["id"]!.GetValue<string>());
            if (!ids.SequenceEqual(StageOrder))
            {
                yield return report.At("/stages", $"must list each stage once, in this order: '{string.Join("', '", StageOrder)}'");
            }
        }

        public IEnumerable<ContentError> EndsOfChildhoodAndAdolescence()
        {
            if (Value("childhood_end_age_years") >= Value("adolescence_end_age_years"))
            {
                yield return report.At("/childhood_end_age_years", "must be less than 'adolescence_end_age_years'");
            }
        }

        public IEnumerable<ContentError> AgesIncrease(string table)
        {
            var ages = values[table]!.AsArray().Select(point => point![AgeKey]!.GetValue<decimal>()).ToList();
            for (var index = 1; index < ages.Count; index++)
            {
                if (ages[index] <= ages[index - 1])
                {
                    yield return report.At(
                        $"/{table}/{index}/{AgeKey}", $"'{AgeKey}' must be greater than that of the previous point");
                }
            }
        }

        // A table of risk that ends too soon or too low would make a life without end.
        public IEnumerable<ContentError> MortalityEndsInCertainDeath()
        {
            var last = values[MortalityTable]!.AsArray().Count - 1;
            var point = values[MortalityTable]![last]!;
            if (point[AgeKey]!.GetValue<decimal>() < Value("mortality_end_min_age_years"))
            {
                yield return report.At(
                    $"/{MortalityTable}/{last}/{AgeKey}", $"the last '{AgeKey}' must not be less than 'mortality_end_min_age_years'");
            }

            if (point["rate_per_year"]!.GetValue<decimal>() < Value("mortality_end_min_rate_per_year"))
            {
                yield return report.At(
                    $"/{MortalityTable}/{last}/rate_per_year",
                    "the last 'rate_per_year' must not be less than 'mortality_end_min_rate_per_year'");
            }
        }

        // So that the table, which is checked to end in death, still says how life ends.
        public IEnumerable<ContentError> MortalityStartsWithinTheTable()
        {
            var lastAge = values[MortalityTable]!.AsArray()[^1]![AgeKey]!.GetValue<decimal>();
            if (Value(MortalityFreeAge) > lastAge)
            {
                yield return report.At(
                    $"/{MortalityFreeAge}", $"must not be greater than the last '{AgeKey}' of '{MortalityTable}'");
            }
        }

        public IEnumerable<ContentError> PairsStartAfterAdolescence()
        {
            if (Value("pair_min_age_years") < Value("adolescence_end_age_years"))
            {
                yield return report.At("/pair_min_age_years", "must not be less than 'adolescence_end_age_years'");
            }
        }

        public IEnumerable<ContentError> SomeOrientationHasWeight()
        {
            if (values["orientation_weights"]!.AsObject().All(weight => weight.Value!.GetValue<decimal>() == 0))
            {
                yield return report.At("/orientation_weights", "at least one weight must be greater than 0");
            }
        }

        // Age, stage and pregnancy are published in one row.
        public IEnumerable<ContentError> TheLivingRowHasOneCadence()
        {
            var cadences = values["publication_cadence"]!.AsObject();
            var age = cadences["age"]!.GetValue<string>();
            foreach (var datum in new[] { "stage", "pregnancy" })
            {
                if (cadences[datum]!.GetValue<string>() != age)
                {
                    yield return report.At($"/publication_cadence/{datum}", $"'{datum}' must have the cadence of 'age'");
                }
            }
        }

        private decimal Value(string name) => values[name]!.GetValue<decimal>();
    }
}
