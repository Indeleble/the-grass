using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

/// <summary>The typed definition of the life cycle and its validation (story ciclo-de-vida-003).</summary>
public sealed class LifecycleDefinitionTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-lifecycle-def-");

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-01 (load)
    [Fact]
    public void BaseData_Typed_ExposesStagesTablesAndSex()
    {
        var definition = Typed<LifecycleDefinition>(Load(Parameters(), Names()), LifecycleBinding.Name);

        Assert.Equal(
            [LifeStageId.Childhood, LifeStageId.Adolescence, LifeStageId.Adulthood, LifeStageId.Maturity, LifeStageId.OldAge],
            definition.Stages.Select(stage => stage.Id));
        Assert.Equal(
            [new Ratio(0, 1), new Ratio(7, 10), new Ratio(1, 1), new Ratio(1, 1), new Ratio(1, 1)],
            definition.Stages.Select(stage => stage.WorkCapacity));
        Assert.Equal(11, definition.MortalityByAge.Count);
        Assert.Equal(new AgePoint(new Ratio(100, 1), new Ratio(1, 1)), definition.MortalityByAge[^1]);
        Assert.Equal(4, definition.FemaleFertilityByAge.Count);
        Assert.Equal(
            [(16, 0), (18, 1), (50, 1), (65, 0)],
            definition.MaleFertilityByAge.Select(point => ((int)point.AgeYears.Numerator, (int)point.Value.Numerator)));
        Assert.Equal(new Ratio(1, 2), definition.FemaleProbability);
        Assert.Equal(
            new OrientationWeights(new Ratio(90, 1), new Ratio(5, 1), new Ratio(5, 1)), definition.Orientation);
        Assert.Equal(new Ratio(5, 1), definition.Orientation.Bisexual);
        Assert.NotEmpty(definition.Funerary.Species);
        Assert.Equal(new Ratio(274, 1), definition.Conception.GestationNaturalDays);
        Assert.Equal(new Ratio(9, 20), definition.Conception.RatePerYear);
    }

    [Fact]
    public void BaseData_Typed_ExposesTheThreeListsOfNames()
    {
        var names = Typed<SettlerNames>(Load(Parameters(), Names()), LifecycleBinding.NamesName);

        Assert.All([names.Female, names.Male, names.Neutral], list => Assert.NotEmpty(list));
        Assert.Contains("Lucía", names.Female);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Load_FemaleProbabilityAtItsLimits_IsValid(int written)
    {
        var data = Parameters();
        data["female_probability"] = written;

        var definition = Typed<LifecycleDefinition>(Load(data, Names()), LifecycleBinding.Name);

        Assert.Equal(new Ratio(written, 1), definition.FemaleProbability);
    }

    [Fact]
    public void Load_OneOrientationWeightAtZero_IsValid()
    {
        var data = Parameters();
        data["orientation_weights"]!["homosexual"] = 0;

        Assert.NotNull(Load(data, Names()));
    }

    // CA-59
    [Fact]
    public void Load_MortalityAgesNotIncreasing_IsRejectedByName()
    {
        var data = Parameters();
        data["mortality_by_age"]![2]!["age_years"] = 1;

        AssertRejected(data, Names(), "mortality_by_age");
    }

    [Fact]
    public void Load_LastMortalityRateBelowOne_IsRejectedByName()
    {
        var data = Parameters();
        data["mortality_by_age"]![10]!["rate_per_year"] = 0.99;

        AssertRejected(data, Names(), "mortality_by_age");
    }

    [Fact]
    public void Load_LastMortalityAgeBelowOneHundred_IsRejectedByName()
    {
        var data = Parameters();
        data["mortality_by_age"]![10]!["age_years"] = 99;

        AssertRejected(data, Names(), "mortality_by_age");
    }

    [Fact]
    public void Load_LastMortalityAtTheLimits_IsValid()
    {
        var data = Parameters();
        data["mortality_by_age"]![10]!["age_years"] = 100;
        data["mortality_by_age"]![10]!["rate_per_year"] = 1;

        Assert.NotNull(Load(data, Names()));
    }

    // TD-126: the bounds that close the table of mortality are of data/, not of the code.
    [Theory]
    [InlineData("mortality_end_min_age_years", 100)]
    [InlineData("mortality_end_min_rate_per_year", 1)]
    public void BaseData_MortalityEndBound_HasTheValueOfTheSpecification(string bound, int expected)
    {
        Assert.Equal(expected, Parameters()[bound]!.GetValue<decimal>());
    }

    [Theory]
    [InlineData("mortality_end_min_age_years", 101)]
    [InlineData("mortality_end_min_rate_per_year", 1.5)]
    public void Load_MortalityEndBoundRaisedInData_RejectsTheBaseTable(string bound, double written)
    {
        var data = Parameters();
        data[bound] = written;

        AssertRejected(data, Names(), "mortality_by_age");
    }

    [Theory]
    [InlineData("mortality_end_min_age_years", "age_years", 90)]
    [InlineData("mortality_end_min_rate_per_year", "rate_per_year", 0.5)]
    public void Load_MortalityEndBoundLoweredInData_AcceptsATableThatEndsThere(string bound, string key, double written)
    {
        var data = Parameters();
        data[bound] = written;
        data["mortality_by_age"]![10]![key] = written;

        Assert.NotNull(Load(data, Names()));
    }

    // A bound of 0 would let a life without end through; above the range of the table, nothing could meet it.
    [Theory]
    [InlineData("mortality_end_min_age_years", 0)]
    [InlineData("mortality_end_min_age_years", 151)]
    [InlineData("mortality_end_min_rate_per_year", 0)]
    [InlineData("mortality_end_min_rate_per_year", 6)]
    public void Load_MortalityEndBoundOutOfItsRange_IsRejectedByName(string bound, int written)
    {
        var data = Parameters();
        data[bound] = written;

        AssertRejected(data, Names(), bound);
    }

    [Theory]
    [InlineData("mortality_end_min_age_years")]
    [InlineData("mortality_end_min_rate_per_year")]
    public void Load_WithoutAMortalityEndBound_IsRejectedByName(string bound)
    {
        var data = Parameters();
        data.Remove(bound);

        var failure = Assert.Throws<ContentLoadException>(() => Load(data, Names()));

        Assert.Contains(
            failure.Errors,
            error => error.Key.Contains(bound, StringComparison.Ordinal) || error.Reason.Contains(bound, StringComparison.Ordinal));
    }

    // CA-01: the value of the specification, typed.
    [Fact]
    public void BaseData_Typed_ExposesTheMortalityFreeAge()
    {
        var definition = Typed<LifecycleDefinition>(Load(Parameters(), Names()), LifecycleBinding.Name);

        Assert.Equal(new Ratio(30, 1), definition.MortalityFreeUntilAgeYears);
    }

    // CA-07, with the base data: average health and no deprivation.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 0)]
    [InlineData(30, 0.003)]
    [InlineData(40, 0.006333333333)]
    [InlineData(100, 1.0)]
    [InlineData(120, 1.0)]
    public void BaseData_YearlyRisk_IsZeroBelowTheMortalityFreeAgeAndTheTableFromIt(int age, double expected)
    {
        var definition = Typed<LifecycleDefinition>(Load(Parameters(), Names()), LifecycleBinding.Name);

        var risk = new DeathRisk(definition, new AverageHealth(definition)).YearlyRisk(new SettlerId(1), new Ratio(age, 1));

        Assert.Equal(expected, (double)risk.Numerator / risk.Denominator, 9);
    }

    // CA-98, CA-59
    [Theory]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public void Load_NegativeMortalityFreeAge_IsRejectedByName(double written)
    {
        var data = Parameters();
        data["mortality_free_until_age_years"] = written;

        AssertRejected(data, Names(), "mortality_free_until_age_years");
    }

    // The upper limit is the age of the last point of the table, not a fixed number.
    [Theory]
    [InlineData(100.5, 100)]
    [InlineData(121, 120)]
    public void Load_MortalityFreeAgeAfterTheLastPoint_IsRejectedByNameNamingTheTable(double written, int lastAge)
    {
        var data = Parameters();
        data["mortality_by_age"]![10]!["age_years"] = lastAge;
        data["mortality_free_until_age_years"] = written;

        var failure = Assert.Throws<ContentLoadException>(() => Load(data, Names()));

        Assert.Contains(
            failure.Errors,
            error => error.Key.Contains("mortality_free_until_age_years", StringComparison.Ordinal)
                && error.Reason.Contains("'mortality_by_age'", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(100, 100)]
    [InlineData(120, 120)]
    public void Load_MortalityFreeAgeAtItsLimits_IsValid(int written, int lastAge)
    {
        var data = Parameters();
        data["mortality_by_age"]![10]!["age_years"] = lastAge;
        data["mortality_free_until_age_years"] = written;

        var definition = Typed<LifecycleDefinition>(Load(data, Names()), LifecycleBinding.Name);

        Assert.Equal(new Ratio(written, 1), definition.MortalityFreeUntilAgeYears);
    }

    [Fact]
    public void Load_WithoutTheMortalityFreeAge_IsRejectedByName()
    {
        var data = Parameters();
        data.Remove("mortality_free_until_age_years");

        var failure = Assert.Throws<ContentLoadException>(() => Load(data, Names()));

        Assert.Contains(
            failure.Errors,
            error => error.Key.Contains("mortality_free_until_age_years", StringComparison.Ordinal)
                || error.Reason.Contains("mortality_free_until_age_years", StringComparison.Ordinal));
    }

    [Fact]
    public void Load_ADifferentMortalityFreeAge_ChangesTheContentHash()
    {
        var other = Parameters();
        other["mortality_free_until_age_years"] = 29;

        Assert.NotEqual(Load(Parameters(), Names()).Hash, Load(other, Names()).Hash);
    }

    // CA-H031-3: with the bindings the game loads, and naming the line of the data file.
    [Theory]
    [InlineData("popler")]
    [InlineData("baobab")]
    public void Load_UnknownFuneraryTree_IsRejectedByNameWithItsLine(string species)
    {
        var data = Parameters();
        data["funerary_species"]!.AsArray().Add(species);

        var failure = Assert.Throws<ContentLoadException>(() => Load(data, Names()));

        var error = Assert.Single(failure.Errors);
        Assert.Contains("funerary_species", error.Key, StringComparison.Ordinal);
        Assert.Contains($"'{species}'", error.Reason, StringComparison.Ordinal);
        Assert.True(error.Line > 0);
    }

    [Fact]
    public void Load_FuneraryTreesOfVegetation_AreValid()
    {
        var data = Parameters();
        data["funerary_species"] = new JsonArray("willow", "poplar");

        Assert.NotNull(Load(data, Names()));
    }

    [Fact]
    public void Load_PairMinAgeBelowTheEndOfAdolescence_IsRejectedByName()
    {
        var data = Parameters();
        data["pair_min_age_years"] = 16;

        AssertRejected(data, Names(), "pair_min_age_years");
    }

    [Fact]
    public void Load_PairMinAgeAtTheEndOfAdolescence_IsValid()
    {
        var data = Parameters();
        data["pair_min_age_years"] = 17;

        Assert.NotNull(Load(data, Names()));
    }

    [Fact]
    public void Load_HealthFactorMinAboveOne_IsRejectedByName()
    {
        var data = Parameters();
        data["health_factor_min"] = 1.1;

        AssertRejected(data, Names(), "health_factor_min");
    }

    [Fact]
    public void Load_ChildhoodEndingAfterAdolescence_IsRejectedByName()
    {
        var data = Parameters();
        data["childhood_end_age_years"] = 18;
        data["adolescence_end_age_years"] = 17;

        AssertRejected(data, Names(), "childhood_end_age_years");
    }

    [Fact]
    public void Load_AllOrientationWeightsZero_IsRejectedByName()
    {
        var data = Parameters();
        data["orientation_weights"] = new JsonObject { ["heterosexual"] = 0, ["homosexual"] = 0, ["bisexual"] = 0 };

        AssertRejected(data, Names(), "orientation_weights");
    }

    [Fact]
    public void Load_NegativeOrientationWeight_IsRejectedByName()
    {
        var data = Parameters();
        data["orientation_weights"]!["heterosexual"] = -1;

        AssertRejected(data, Names(), "heterosexual");
    }

    [Theory]
    [InlineData("female_names")]
    [InlineData("male_names")]
    [InlineData("neutral_names")]
    public void Load_EmptyListOfNames_IsRejectedByName(string list)
    {
        var names = Names();
        names[list] = new JsonArray();

        AssertRejected(Parameters(), names, list);
    }

    [Fact]
    public void Load_StagesOutOfOrder_IsRejectedByName()
    {
        var data = Parameters();
        var stages = data["stages"]!.AsArray();
        var first = stages[0]!["id"]!.GetValue<string>();
        stages[0]!["id"] = stages[1]!["id"]!.GetValue<string>();
        stages[1]!["id"] = first;

        AssertRejected(data, Names(), "stages");
    }

    // CA-93
    [Theory]
    [InlineData("male_fertility_by_age")]
    [InlineData("female_fertility_by_age")]
    public void Load_FertilityAgesNotIncreasing_IsRejectedByName(string table)
    {
        var data = Parameters();
        data[table]![1]!["age_years"] = 16;

        AssertRejected(data, Names(), table);
    }

    [Theory]
    [InlineData("male_fertility_by_age", 1.01)]
    [InlineData("female_fertility_by_age", -0.01)]
    public void Load_FertilityOutOfZeroToOne_IsRejectedByName(string table, double value)
    {
        var data = Parameters();
        data[table]![1]!["fertility"] = value;

        AssertRejected(data, Names(), "fertility");
    }

    [Fact]
    public void Load_RejectedValue_NamesTheParameterInSingleQuotes()
    {
        var data = Parameters();
        data["mortality_by_age"]![10]!["rate_per_year"] = 0.5;

        var failure = Assert.Throws<ContentLoadException>(() => Load(data, Names()));

        Assert.Contains(failure.Errors, error => error.Reason.Contains('\'', StringComparison.Ordinal));
    }

    [Fact]
    public void Load_TwiceTheSameData_GivesTheSameContentHash()
    {
        Assert.Equal(Load(Parameters(), Names()).Hash, Load(Parameters(), Names()).Hash);
    }

    [Fact]
    public void Load_ADifferentValue_ChangesTheContentHash()
    {
        var other = Parameters();
        other["female_probability"] = 0.4;
        var names = Names();
        names["neutral_names"]!.AsArray()[0] = "Zafiro";

        var baseHash = Load(Parameters(), Names()).Hash;

        Assert.NotEqual(baseHash, Load(other, Names()).Hash);
        Assert.NotEqual(baseHash, Load(Parameters(), names).Hash);
    }

    // CA-H030-1 and CA-H030-2: the base data is typed with the vocabulary of PublicationCadences.
    [Fact]
    public void BaseData_Typed_ExposesThePublicationCadences()
    {
        var definition = Typed<LifecycleDefinition>(Load(Parameters(), Names()), LifecycleBinding.Name);

        Assert.Equal(
            new LifecycleCadences(
                Identity: PublicationCadence.Daily,
                Age: PublicationCadence.PerStep,
                Stage: PublicationCadence.PerStep,
                Pregnancy: PublicationCadence.PerStep,
                Death: PublicationCadence.Daily,
                Summary: PublicationCadence.PerStep),
            definition.Cadences);
    }

    [Fact]
    public void Load_ADifferentSummaryCadence_IsTyped()
    {
        var data = Parameters();
        data["publication_cadence"]!["summary"] = "daily";

        var definition = Typed<LifecycleDefinition>(Load(data, Names()), LifecycleBinding.Name);

        Assert.Equal(PublicationCadence.Daily, definition.Cadences.Summary);
    }

    // Age, stage and pregnancy travel in one row, so they cannot differ.
    [Theory]
    [InlineData("stage")]
    [InlineData("pregnancy")]
    public void Load_ADifferentCadenceWithinTheLivingRow_IsRejectedByName(string datum)
    {
        var data = Parameters();
        data["publication_cadence"]![datum] = "daily";

        AssertRejected(data, Names(), datum);
    }

    // The sheets carry text and have no per step form.
    [Theory]
    [InlineData("identity", "per_step")]
    [InlineData("death", "per_step")]
    [InlineData("summary", "step")]
    public void Load_ACadenceTheDatumDoesNotHave_IsRejectedByName(string datum, string cadence)
    {
        var data = Parameters();
        data["publication_cadence"]![datum] = cadence;

        AssertRejected(data, Names(), datum);
    }

    // CA-H030-4: how often the view gets a datum is not part of the simulation.
    [Fact]
    public void Load_ADifferentCadence_KeepsTheContentHash()
    {
        var other = Parameters();
        other["publication_cadence"]!["summary"] = "daily";

        Assert.Equal(Load(Parameters(), Names()).Hash, Load(other, Names()).Hash);
    }

    // TD-127: a decomposed accent would let the same name in twice, past the check of duplicates of the schema.
    [Theory]
    [InlineData("female_names")]
    [InlineData("male_names")]
    [InlineData("neutral_names")]
    public void Load_ANameThatIsNotInFormC_IsRejectedByName(string list)
    {
        var names = Names();
        names[list]!.AsArray().Add("Ine\u0301s");

        AssertRejected(Parameters(), names, list);
    }

    private static T Typed<T>(ContentSet content, string name) =>
        Assert.IsAssignableFrom<IContentTable<T>>(content.Tables[name]).Get(0);

    private static JsonObject Parameters() => Read(LifecycleBinding.DataPath);

    private static JsonObject Names() => Read(LifecycleBinding.NamesDataPath);

    private static JsonObject Read(string relative)
    {
        var text = File.ReadAllText(Path.Combine(DataFolderTests.Find(), relative));
        Assert.True(JsoncReader.TryRead(relative, text, out var document, out var error), error?.ToString());
        return document.Root!.AsObject();
    }

    private ContentSet Load(JsonObject parameters, JsonObject names)
    {
        LifecycleDataBindings.CopyCitedTables(_folder.FullName);
        Write(LifecycleBinding.DataPath, parameters);
        Write(LifecycleBinding.NamesDataPath, names);
        return new ContentLoader(
            _folder.FullName, LifecycleDataBindings.CitedTables, [],
            parameters: [LifecycleBinding.Parameters(), LifecycleBinding.Names]).Load();
    }

    private void Write(string relative, JsonObject data)
    {
        var schema = Path.ChangeExtension(relative, ".schema.json");
        var target = Path.Combine(_folder.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(Path.Combine(DataFolderTests.Find(), schema), Path.Combine(_folder.FullName, schema), overwrite: true);
        File.WriteAllText(target, data.ToJsonString());
    }

    private void AssertRejected(JsonObject parameters, JsonObject names, string name)
    {
        var failure = Assert.Throws<ContentLoadException>(() => Load(parameters, names));

        Assert.Contains(failure.Errors, error => error.Key.Contains(name, StringComparison.Ordinal));
    }

    private sealed class AverageHealth(LifecycleDefinition definition) : IHealthInputs
    {
        public Ratio EffectiveHealth(SettlerId settler) => definition.Health.ReferencePoints;

        public Ratio ExtraYearlyRisk(SettlerId settler) => new(0, 1);

        public bool IsInDeprivation(SettlerId settler) => false;
    }
}
